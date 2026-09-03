using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportDefinitions.Events;

public sealed record ReportDefinitionCreated(Guid ReportDefinitionId, Guid TenantId, string Code, string ProviderKey) : DomainEvent;

public sealed record ReportDefinitionUpdated(Guid ReportDefinitionId) : DomainEvent;

public sealed record ReportDefinitionActivated(Guid ReportDefinitionId) : DomainEvent;

public sealed record ReportDefinitionDeactivated(Guid ReportDefinitionId) : DomainEvent;

public sealed record ReportDefinitionArchived(Guid ReportDefinitionId) : DomainEvent;
