using ERP.SharedKernel.Domain;

namespace ERP.Modules.Permission.Domain.Catalog.Events;

public sealed record PermissionDefinitionRegistered(Guid PermissionDefinitionId, string Code) : DomainEvent;

public sealed record PermissionDefinitionDeprecated(Guid PermissionDefinitionId, string Code) : DomainEvent;
