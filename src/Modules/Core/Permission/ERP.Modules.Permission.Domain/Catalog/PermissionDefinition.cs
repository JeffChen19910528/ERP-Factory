using System.Text.RegularExpressions;
using ERP.Modules.Permission.Domain.Catalog.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Permission.Domain.Catalog;

/// <summary>
/// Aggregate Root. The platform-wide catalog of assignable permission codes
/// (format: Module.Resource.Action - security-standard.md). Not tenant-scoped: every module
/// registers its own permissions once at the platform level; Roles then grant them per Tenant.
/// </summary>
public sealed partial class PermissionDefinition : AggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;

    public string Module { get; private set; } = null!;

    public string Resource { get; private set; } = null!;

    public string Action { get; private set; } = null!;

    public string? Description { get; private set; }

    public PermissionDefinitionStatus Status { get; private set; }

    private PermissionDefinition()
    {
    }

    private PermissionDefinition(Guid id, string module, string resource, string action, string? description, Guid createdBy)
        : base(id)
    {
        Module = module;
        Resource = resource;
        Action = action;
        Code = $"{module}.{resource}.{action}";
        Description = description;
        Status = PermissionDefinitionStatus.Active;
        MarkCreated(createdBy);
    }

    public static PermissionDefinition Register(string module, string resource, string action, string? description, Guid createdBy)
    {
        if (!CodeSegmentRegex().IsMatch(module) || !CodeSegmentRegex().IsMatch(resource) || !CodeSegmentRegex().IsMatch(action))
        {
            throw new DomainException(
                "PERMISSION_CODE_INVALID",
                "Module, Resource and Action must each be a non-empty PascalCase-safe segment (Module.Resource.Action).");
        }

        var definition = new PermissionDefinition(Guid.NewGuid(), module, resource, action, description, createdBy);
        definition.RaiseDomainEvent(new PermissionDefinitionRegistered(definition.Id, definition.Code));
        return definition;
    }

    public void Deprecate(Guid actorId)
    {
        if (Status == PermissionDefinitionStatus.Deprecated)
        {
            throw new BusinessRuleViolationException("PERMISSION_ALREADY_DEPRECATED", "This permission is already deprecated.");
        }

        Status = PermissionDefinitionStatus.Deprecated;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PermissionDefinitionDeprecated(Id, Code));
    }

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9]*$")]
    private static partial Regex CodeSegmentRegex();
}
