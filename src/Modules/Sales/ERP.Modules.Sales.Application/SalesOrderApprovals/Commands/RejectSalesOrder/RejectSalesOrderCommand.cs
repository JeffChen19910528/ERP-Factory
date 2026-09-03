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

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.RejectSalesOrder;

/// <summary>Records a Reject decision - always terminal for the whole chain, regardless of level or
/// parallel group (see SalesOrderApproval.RecordDecision's doc comment for the rationale).</summary>
public sealed record RejectSalesOrderCommand(Guid SalesOrderId, int? StepNumber, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Reject";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class RejectSalesOrderCommandValidator : AbstractValidator<RejectSalesOrderCommand>
{
    public RejectSalesOrderCommandValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class RejectSalesOrderCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository,
    SalesOrderRepository salesOrderRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RejectSalesOrderCommand>
{
    public async Task Handle(RejectSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        var stepNumber = request.StepNumber ?? ActionableStepResolver.ResolveSingleActionableStep(approval);

        approval.RecordDecision(stepNumber, currentUser.UserId, approved: false, request.Reason, currentUser.UserId);
        salesOrderApprovalRepository.Update(approval);

        if (approval.Status == SalesOrderApprovalStatus.Rejected)
        {
            var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
                ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

            order.Reject(request.Reason, currentUser.UserId);
            salesOrderRepository.Update(order);

            if (approval.WorkflowInstanceId is { } workflowInstanceId)
            {
                await workflowService.RejectAsync(workflowInstanceId, request.Reason, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
