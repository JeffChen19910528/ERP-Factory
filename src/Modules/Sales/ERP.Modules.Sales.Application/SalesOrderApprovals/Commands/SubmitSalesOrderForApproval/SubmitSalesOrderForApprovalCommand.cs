using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalAggregate = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.SubmitSalesOrderForApproval;

/// <summary>
/// Submits a Draft Sales Order for approval: transitions the order itself (Draft -> PendingApproval),
/// resolves a fresh approval chain via IApprovalChainResolver (Department/Amount/Company/Role, per
/// this feature's Metadata requirement - "Approval rules must never be hardcoded"), creates (or, if
/// this order was previously Rejected/Recalled, resubmits) the SalesOrderApproval aggregate, and starts
/// a Workflow module instance purely for cross-cutting visibility (see SalesOrderApproval's own doc
/// comment for why the actual multi-level/parallel decision logic lives in Sales, not Workflow).
/// </summary>
public sealed record SubmitSalesOrderForApprovalCommand(Guid SalesOrderId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "SubmitForApproval";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class SubmitSalesOrderForApprovalCommandValidator : AbstractValidator<SubmitSalesOrderForApprovalCommand>
{
    public SubmitSalesOrderForApprovalCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class SubmitSalesOrderForApprovalCommandHandler(
    SalesOrderRepository salesOrderRepository,
    SalesOrderApprovalRepository salesOrderApprovalRepository,
    ICustomerValidationService customerValidationService,
    IApprovalChainResolver approvalChainResolver,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitSalesOrderForApprovalCommand, Guid>
{
    private const string DocumentType = "SALES_APPROVAL";
    private const string TargetModule = "Sales.SalesOrder";

    public async Task<Guid> Handle(SubmitSalesOrderForApprovalCommand request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        order.Submit(currentUser.UserId);

        var customer = await customerValidationService.GetAsync(order.CustomerId, cancellationToken);
        var context = new ApprovalChainContext(order.CompanyId, order.DepartmentId, order.TotalAmount, customer.Category);
        var steps = approvalChainResolver.Resolve(context);

        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(order.Id, cancellationToken);
        if (approval is null)
        {
            approval = SalesOrderApprovalAggregate.Create(currentUser.TenantId, order.CompanyId, order.Id, steps, currentUser.UserId);
            salesOrderApprovalRepository.Add(approval);
        }
        else
        {
            approval.Resubmit(steps, currentUser.UserId);
            salesOrderApprovalRepository.Update(approval);
        }

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, order.Id.ToString(), cancellationToken);
        approval.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        salesOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return approval.Id;
    }
}
