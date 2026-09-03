using ERP.SharedKernel.Domain;

namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions.Events;

public sealed record DashboardDefinitionCreated(Guid DashboardDefinitionId, Guid TenantId, string Code) : DomainEvent;

public sealed record DashboardDefinitionUpdated(Guid DashboardDefinitionId) : DomainEvent;

public sealed record DashboardDefinitionActivated(Guid DashboardDefinitionId) : DomainEvent;

public sealed record DashboardDefinitionDeactivated(Guid DashboardDefinitionId) : DomainEvent;

public sealed record DashboardDefinitionArchived(Guid DashboardDefinitionId) : DomainEvent;

public sealed record DashboardWidgetAdded(Guid DashboardDefinitionId, Guid WidgetId) : DomainEvent;

public sealed record DashboardWidgetUpdated(Guid DashboardDefinitionId, Guid WidgetId) : DomainEvent;

public sealed record DashboardWidgetRemoved(Guid DashboardDefinitionId, Guid WidgetId) : DomainEvent;

public sealed record DashboardWidgetRepositioned(Guid DashboardDefinitionId, Guid WidgetId) : DomainEvent;
