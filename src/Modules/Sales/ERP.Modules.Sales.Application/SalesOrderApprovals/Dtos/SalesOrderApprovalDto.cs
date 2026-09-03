namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;

public sealed record ApprovalStepDto(
    Guid Id, int StepNumber, int Level, string ApproverRole, string Status, Guid? AssignedApproverId, Guid? DecidedByApproverId, DateTimeOffset? DueAt);

public sealed record ApprovalHistoryEntryDto(
    Guid Id, int? StepNumber, Guid ApproverId, string Decision, string? Reason, DateTimeOffset DecidedAt, string PreviousStatus, string NewStatus);

public sealed record SalesOrderApprovalDto(
    Guid Id,
    Guid SalesOrderId,
    string Status,
    int CurrentLevel,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<ApprovalStepDto> Steps,
    IReadOnlyCollection<ApprovalHistoryEntryDto> History);

/// <summary>One row in the Approval Inbox / Pending Approval List.</summary>
public sealed record PendingApprovalSummaryDto(
    Guid SalesOrderApprovalId,
    Guid SalesOrderId,
    string SalesOrderCode,
    decimal TotalAmount,
    int CurrentLevel,
    IReadOnlyCollection<string> CurrentLevelApproverRoles,
    DateTimeOffset SubmittedAt);

/// <summary>Backs the Dashboard requirement (Pending Approval / Rejected Orders / Approval Statistics).</summary>
public sealed record ApprovalDashboardDto(
    int PendingCount,
    int ApprovedCount,
    int RejectedCount,
    int RecalledCount,
    decimal PendingTotalAmount,
    double? AverageApprovalHours);
