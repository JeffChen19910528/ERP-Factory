using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalStatus = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApprovalStatus;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.RecallSalesOrder;

/// <summary>The submitter withdraws a Pending Approval order back to Draft. Unlike Approve/Reject, this
/// does not require a specific step - it withdraws the whole chain regardless of which level it is at.</summary>
public sealed record RecallSalesOrderCommand(Guid SalesOrderId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Recall";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class RecallSalesOrderCommandValidator : AbstractValidator<RecallSalesOrderCommand>
{
    public RecallSalesOrderCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class RecallSalesOrderCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository,
    SalesOrderRepository salesOrderRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RecallSalesOrderCommand>
{
    public async Task Handle(RecallSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        order.Recall(currentUser.UserId);
        salesOrderRepository.Update(order);

        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken);
        if (approval is not null && approval.Status == SalesOrderApprovalStatus.Pending)
        {
            // Only recall the approval itself when withdrawing a still-Pending chain. A Rejected
            // chain is left as-is (its history stays queryable) until a fresh
            // SubmitSalesOrderForApprovalCommand calls Resubmit() - see that command's doc comment.
            approval.Recall(currentUser.UserId);
            salesOrderApprovalRepository.Update(approval);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
