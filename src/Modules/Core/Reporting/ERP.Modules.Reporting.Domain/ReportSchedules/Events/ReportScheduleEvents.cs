using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportSchedules.Events;

public sealed record ReportScheduleCreated(Guid ReportScheduleId, Guid TenantId, Guid ReportDefinitionId, string CronExpression) : DomainEvent;

public sealed record ReportScheduleUpdated(Guid ReportScheduleId, string CronExpression) : DomainEvent;

public sealed record ReportSchedulePaused(Guid ReportScheduleId) : DomainEvent;

public sealed record ReportScheduleResumed(Guid ReportScheduleId, string CronExpression) : DomainEvent;

public sealed record ReportScheduleDeleted(Guid ReportScheduleId) : DomainEvent;
