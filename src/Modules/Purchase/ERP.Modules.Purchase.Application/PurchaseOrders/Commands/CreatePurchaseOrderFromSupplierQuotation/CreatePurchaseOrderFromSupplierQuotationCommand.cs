using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;
using PurchaseOrderAggregate = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;
using PurchaseOrderLineInput = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderLineInput;
using SupplierQuotationStatus = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotationStatus;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreatePurchaseOrderFromSupplierQuotation;

/// <summary>One requested line: which of the source Supplier Quotation's own lines to order against, the
/// delivery Warehouse, and how much of it (OrderQuantity). Every other field (ProductId, UnitPrice,
/// DiscountPercentage, TaxProfileId) is resolved server-side from the referenced quotation line - never
/// re-entered or re-negotiated at this step, since the price was already fixed when the quotation was
/// Accepted (BA spec's "Input (Create From Supplier Quotation)" section).</summary>
public sealed record CreatePurchaseOrderFromSupplierQuotationLineInput(Guid SourceSupplierQuotationLineId, Guid WarehouseId, decimal OrderQuantity);

public sealed record CreatePurchaseOrderFromSupplierQuotationCommand(
    Guid SupplierQuotationId,
    DateOnly ExpectedDeliveryDate,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreatePurchaseOrderFromSupplierQuotationLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseOrder";
    public string Action => "CreateFromSupplierQuotation";
    public string? EntityId => null;
}

public sealed class CreatePurchaseOrderFromSupplierQuotationCommandValidator : AbstractValidator<CreatePurchaseOrderFromSupplierQuotationCommand>
{
    public CreatePurchaseOrderFromSupplierQuotationCommandValidator()
    {
        RuleFor(x => x.SupplierQuotationId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.SourceSupplierQuotationLineId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.OrderQuantity).GreaterThan(0);
        });
    }
}

/// <summary>
/// The source SupplierQuotation must exist, belong to the same Company, and be Accepted. Every requested
/// line's SourceSupplierQuotationLineId must belong to that quotation, and OrderQuantity must not exceed its
/// remaining outstanding quantity (Partial Order - see
/// docs/specifications/usecases/purchase/PurchaseOrder.md's "Partial Order and Outstanding Quantity"
/// section). Both cross-aggregate rules live here (Application layer), not inside PurchaseOrder.Create,
/// since aggregates never reference another aggregate directly.
/// </summary>
public sealed class CreatePurchaseOrderFromSupplierQuotationCommandHandler(
    IPurchaseOrderRepository purchaseOrderRepository,
    ISupplierQuotationRepository supplierQuotationRepository,
    IPurchaseOrderSearchReadStore purchaseOrderSearchReadStore,
    IWarehouseValidationService warehouseValidationService,
    IPurchaseOrderNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePurchaseOrderFromSupplierQuotationCommand, Guid>
{
    public async Task<Guid> Handle(CreatePurchaseOrderFromSupplierQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Purchase Order.");

        var quotation = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        quotation.EnsureBelongsToCompany(companyId);

        if (quotation.Status != SupplierQuotationStatus.Accepted)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_SOURCE_QUOTATION_NOT_ACCEPTED", "Only an Accepted Supplier Quotation can be converted into a Purchase Order.");
        }

        var quotationLinesById = quotation.Lines.ToDictionary(l => l.Id);

        foreach (var line in request.Lines)
        {
            if (!quotationLinesById.ContainsKey(line.SourceSupplierQuotationLineId))
            {
                throw new BusinessRuleViolationException("PURCHASE_ORDER_LINE_NOT_ON_SOURCE_QUOTATION", $"Supplier Quotation line '{line.SourceSupplierQuotationLineId}' is not on the referenced quotation.");
            }

            var warehouse = await warehouseValidationService.GetAsync(line.WarehouseId, cancellationToken);
            if (!warehouse.Exists)
            {
                throw new DomainException("WAREHOUSE_NOT_FOUND", $"The referenced Warehouse '{line.WarehouseId}' does not exist.");
            }

            if (!warehouse.IsActive)
            {
                throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", $"Warehouse '{line.WarehouseId}' must be Active.");
            }
        }

        var requestedLineIds = request.Lines.Select(l => l.SourceSupplierQuotationLineId).ToArray();
        var orderedByLineId = await purchaseOrderSearchReadStore.GetOrderedQuantityAsync(requestedLineIds, cancellationToken);

        var lines = new List<PurchaseOrderLineInput>();
        foreach (var line in request.Lines)
        {
            var quotationLine = quotationLinesById[line.SourceSupplierQuotationLineId];
            var alreadyOrdered = orderedByLineId.GetValueOrDefault(line.SourceSupplierQuotationLineId, 0m);
            var outstanding = quotationLine.Quantity - alreadyOrdered;

            if (line.OrderQuantity > outstanding)
            {
                throw new BusinessRuleViolationException("PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING", $"Order quantity for Supplier Quotation line '{line.SourceSupplierQuotationLineId}' exceeds its remaining outstanding quantity of {outstanding}.");
            }

            lines.Add(new PurchaseOrderLineInput(
                quotationLine.Id, quotationLine.ProductId, line.WarehouseId, line.OrderQuantity, quotationLine.UnitPrice,
                quotationLine.DiscountPercentage, quotationLine.TaxProfileId));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var order = PurchaseOrderAggregate.Create(
            currentUser.TenantId, companyId, code, quotation.Id, quotation.SupplierId, currentUser.UserId, currentUser.UserName,
            quotation.CurrencyId, quotation.ExchangeRate, request.ExpectedDeliveryDate, request.Incoterms ?? quotation.Incoterms,
            request.PaymentTerms ?? quotation.PaymentTerms, request.Remark, lines, currentUser.UserId);

        purchaseOrderRepository.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.Id;
    }
}
