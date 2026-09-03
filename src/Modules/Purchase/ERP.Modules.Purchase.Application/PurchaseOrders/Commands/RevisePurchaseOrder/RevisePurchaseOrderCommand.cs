using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.Common.Services;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using PurchaseOrderAggregate = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;
using PurchaseOrderLineInput = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderLineInput;
using PurchaseOrderStatus = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderStatus;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Commands.RevisePurchaseOrder;

/// <summary>
/// NewExpectedDeliveryDate is a required input rather than copied unchanged from the previous version - a
/// Revision exists precisely to correct terms such as a delivery date slip (BA spec's "Revision" section),
/// the same "fresh value required, not silently copied forward" convention RFQ's NewExpirationDate and
/// Supplier Quotation's NewValidUntil already establish, adapted here since Purchase Order has no validity
/// boundary field of its own to go stale.
/// </summary>
public sealed record RevisePurchaseOrderCommand(Guid PurchaseOrderId, DateOnly NewExpectedDeliveryDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseOrder";
    public string Action => "Revise";
    public string? EntityId => PurchaseOrderId.ToString();
}

public sealed class RevisePurchaseOrderCommandValidator : AbstractValidator<RevisePurchaseOrderCommand>
{
    public RevisePurchaseOrderCommandValidator() => RuleFor(x => x.PurchaseOrderId).NotEmpty();
}

/// <summary>
/// Application-layer orchestration, identical shape to ReviseSupplierQuotationCommandHandler: loads the
/// previous PurchaseOrder, marks it superseded, then replays its lines/header (including each line's own
/// SourceSupplierQuotationLineId - critical for GetOrderedQuantityAsync's own sum, since the previous
/// version's lines stop counting the instant it becomes Cancelled) through the ordinary Create factory - no
/// second, parallel construction path inside the aggregate itself. Guards Status is Submitted/Approved/
/// Rejected only (not Draft - keep editing directly; not Cancelled - a cancelled commitment is called off
/// entirely, a brand-new Create is the correct action, not a Revision).
/// </summary>
public sealed class RevisePurchaseOrderCommandHandler(
    IPurchaseOrderRepository purchaseOrderRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<RevisePurchaseOrderCommand, Guid>
{
    public async Task<Guid> Handle(RevisePurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var previous = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        previous.EnsureBelongsToCompany(companyId);

        if (previous.Status is not (PurchaseOrderStatus.Submitted or PurchaseOrderStatus.Approved or PurchaseOrderStatus.Rejected))
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_REVISION_INVALID_SOURCE", "Only a Submitted, Approved, or Rejected Purchase Order can be revised.");
        }

        previous.MarkSupersededByRevision(currentUser.UserId);

        var newCode = RevisionCodeGenerator.NextCode(previous.Code);
        var lines = previous.Lines
            .Select(l => new PurchaseOrderLineInput(l.SourceSupplierQuotationLineId, l.ProductId, l.WarehouseId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId))
            .ToArray();

        var revision = PurchaseOrderAggregate.Create(
            currentUser.TenantId, previous.CompanyId, newCode, previous.SourceSupplierQuotationId, previous.SupplierId,
            previous.BuyerId, previous.BuyerName, previous.CurrencyId, previous.ExchangeRate, request.NewExpectedDeliveryDate,
            previous.Incoterms, previous.PaymentTerms, previous.Remark, lines, currentUser.UserId,
            previousPurchaseOrderId: previous.Id);

        purchaseOrderRepository.Update(previous);
        purchaseOrderRepository.Add(revision);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return revision.Id;
    }
}
