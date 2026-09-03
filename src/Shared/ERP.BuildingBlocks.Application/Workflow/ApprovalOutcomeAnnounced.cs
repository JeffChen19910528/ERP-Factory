using MediatR;

namespace ERP.BuildingBlocks.Application.Workflow;

/// <summary>
/// Published by the Workflow module whenever a WorkflowInstance reaches a final Approved or a
/// Rejected outcome. Lives here (not in Workflow's own Domain) so that any business module can react
/// to approval outcomes - per docs/specifications/workflows/ApprovalWorkflow.md ("Business modules
/// submit a WorkflowInstance and react to its Domain Events - they never implement approval state
/// transitions themselves") - without taking a compile-time dependency on Workflow.Domain, mirroring
/// the existing AuditEntryRequested/NotificationRequested pattern from Phase 1.
/// </summary>
public sealed record ApprovalOutcomeAnnounced(
    Guid WorkflowInstanceId,
    string TargetModule,
    string TargetEntityId,
    bool IsApproved,
    bool IsFinal,
    string? Reason) : INotification;
