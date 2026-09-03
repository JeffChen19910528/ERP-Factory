using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportExecutions.Events;

public sealed record ReportExecutionRequested(Guid ReportExecutionId, Guid TenantId, Guid ReportDefinitionId, bool IsScheduled) : DomainEvent;

public sealed record ReportExecutionStarted(Guid ReportExecutionId) : DomainEvent;

public sealed record ReportExecutionCompleted(Guid ReportExecutionId, Guid TenantId, bool IsScheduled, string? NotificationRecipient) : DomainEvent;

public sealed record ReportExecutionFailed(Guid ReportExecutionId, Guid TenantId, bool IsScheduled, string? NotificationRecipient, string ErrorMessage) : DomainEvent;
