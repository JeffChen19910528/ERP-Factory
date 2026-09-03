using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.OverrideSalesOrderApproval;

/// <summary>
/// Administrative bypass gated by the `Sales.Order.Override` permission (never granted by default -
/// see the module README's Permission section) - force-concludes an in-progress approval, skipping
/// every remaining step, and immediately transitions the linked SalesOrder to Approved or Rejected.
/// </summary>
public sealed record OverrideSalesOrderApprovalCommand(Guid SalesOrderId, bool Approved, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "OverrideApproval";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class OverrideSalesOrderApprovalCommandValidator : AbstractValidator<OverrideSalesOrderApprovalCommand>
{
    public OverrideSalesOrderApprovalCommandValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class OverrideSalesOrderApprovalCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository,
    SalesOrderRepository salesOrderRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<OverrideSalesOrderApprovalCommand>
{
    public async Task Handle(OverrideSalesOrderApprovalCommand request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        approval.Override(request.Approved, request.Reason, currentUser.UserId);
        salesOrderApprovalRepository.Update(approval);

        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        if (request.Approved)
        {
            order.Approve(currentUser.UserId);
        }
        else
        {
            order.Reject(request.Reason, currentUser.UserId);
        }

        salesOrderRepository.Update(order);

        if (approval.WorkflowInstanceId is { } workflowInstanceId)
        {
            if (request.Approved)
            {
                await workflowService.ApproveAsync(workflowInstanceId, $"Overridden: {request.Reason}", cancellationToken);
            }
            else
            {
                await workflowService.RejectAsync(workflowInstanceId, $"Overridden: {request.Reason}", cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
