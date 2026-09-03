using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CancelPurchaseOrder;

public sealed record CancelPurchaseOrderCommand(Guid PurchaseOrderId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseOrder";
    public string Action => "Cancel";
    public string? EntityId => PurchaseOrderId.ToString();
}

public sealed class CancelPurchaseOrderCommandValidator : AbstractValidator<CancelPurchaseOrderCommand>
{
    public CancelPurchaseOrderCommandValidator() => RuleFor(x => x.PurchaseOrderId).NotEmpty();
}

/// <summary>Cancelling releases any quantity this Purchase Order had claimed back to its source Supplier
/// Quotation's outstanding pool - falls directly out of GetOrderedQuantityAsync's own `Status != Cancelled`
/// filter, no special-case code needed here.</summary>
public sealed class CancelPurchaseOrderCommandHandler(
    IPurchaseOrderRepository purchaseOrderRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelPurchaseOrderCommand>
{
    public async Task Handle(CancelPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var order = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        order.EnsureBelongsToCompany(companyId);
        order.Cancel(currentUser.UserId);

        purchaseOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
