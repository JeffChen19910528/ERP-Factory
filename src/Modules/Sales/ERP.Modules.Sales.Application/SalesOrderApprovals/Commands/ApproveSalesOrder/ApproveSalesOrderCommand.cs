using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalStatus = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApprovalStatus;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.ApproveSalesOrder;

/// <summary>
/// Records an Approve decision for one step of a Sales Order's approval chain. If a `StepNumber` is
/// not given, the single actionable step at the chain's current level is used - an explicit
/// `StepNumber` is required when a parallel group has more than one actionable step. Only once
/// SalesOrderApproval itself concludes Approved does this handler call SalesOrder.Approve() - this
/// aggregate never decides approval itself (docs/specifications/workflows/ApprovalWorkflow.md).
/// </summary>
public sealed record ApproveSalesOrderCommand(Guid SalesOrderId, int? StepNumber, string? Comment) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Approve";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class ApproveSalesOrderCommandValidator : AbstractValidator<ApproveSalesOrderCommand>
{
    public ApproveSalesOrderCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class ApproveSalesOrderCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository,
    SalesOrderRepository salesOrderRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ApproveSalesOrderCommand>
{
    public async Task Handle(ApproveSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        var stepNumber = request.StepNumber ?? ActionableStepResolver.ResolveSingleActionableStep(approval);

        approval.RecordDecision(stepNumber, currentUser.UserId, approved: true, request.Comment, currentUser.UserId);
        salesOrderApprovalRepository.Update(approval);

        if (approval.Status == SalesOrderApprovalStatus.Approved)
        {
            var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
                ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

            order.Approve(currentUser.UserId);
            salesOrderRepository.Update(order);

            if (approval.WorkflowInstanceId is { } workflowInstanceId)
            {
                await workflowService.ApproveAsync(workflowInstanceId, request.Comment, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
