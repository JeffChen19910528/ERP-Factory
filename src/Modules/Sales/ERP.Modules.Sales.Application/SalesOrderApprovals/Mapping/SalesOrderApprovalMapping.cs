using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using SalesOrderApprovalEntity = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Mapping;

public static class SalesOrderApprovalMapping
{
    public static SalesOrderApprovalDto ToDto(this SalesOrderApprovalEntity approval) => new(
        approval.Id,
        approval.SalesOrderId,
        approval.Status.ToString(),
        approval.CurrentLevel,
        approval.WorkflowInstanceId,
        approval.Steps.Select(s => new ApprovalStepDto(
            s.Id, s.StepNumber, s.Level, s.ApproverRole, s.Status.ToString(), s.AssignedApproverId, s.DecidedByApproverId, s.DueAt)).ToArray(),
        approval.History.OrderBy(h => h.DecidedAt).Select(h => new ApprovalHistoryEntryDto(
            h.Id, h.StepNumber, h.ApproverId, h.Decision.ToString(), h.Reason, h.DecidedAt, h.PreviousStatus.ToString(), h.NewStatus.ToString())).ToArray());
}
