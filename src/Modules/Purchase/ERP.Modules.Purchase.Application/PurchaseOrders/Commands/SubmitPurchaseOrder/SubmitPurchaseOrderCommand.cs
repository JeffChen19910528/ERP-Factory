using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Commands.SubmitPurchaseOrder;

public sealed record SubmitPurchaseOrderCommand(Guid PurchaseOrderId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseOrder";
    public string Action => "Submit";
    public string? EntityId => PurchaseOrderId.ToString();
}

public sealed class SubmitPurchaseOrderCommandValidator : AbstractValidator<SubmitPurchaseOrderCommand>
{
    public SubmitPurchaseOrderCommandValidator() => RuleFor(x => x.PurchaseOrderId).NotEmpty();
}

/// <summary>
/// Submitting a Purchase Order starts an approval instance in the Workflow module - this handler never
/// decides Approve/Reject itself, mirroring SubmitSupplierQuotationCommandHandler exactly.
/// </summary>
public sealed class SubmitPurchaseOrderCommandHandler(
    IPurchaseOrderRepository purchaseOrderRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitPurchaseOrderCommand>
{
    private const string DocumentType = "PurchaseOrderApproval";
    private const string TargetModule = "Purchase.PurchaseOrder";

    public async Task Handle(SubmitPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var order = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        order.EnsureBelongsToCompany(companyId);
        order.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, order.Id.ToString(), cancellationToken);
        order.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        purchaseOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
