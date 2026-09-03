using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Audit.Domain.AuditLogs;

/// <summary>
/// Aggregate Root. Audit owns Audit (module-boundary-standard.md); records are immutable once
/// created (security-standard.md: "Audit records are immutable") - there is deliberately no Update
/// or Delete method, and no soft-delete either (AggregateRoot's DeletedAt/DeletedBy are simply never
/// set for this aggregate). This is the platform's single audit trail written by every module
/// through the shared AuditEntryRequested event, never by a direct cross-module call.
/// </summary>
public sealed class AuditLog : TenantOwnedAggregateRoot<Guid>
{
    public Guid? CompanyId { get; private set; }

    public Guid ActorId { get; private set; }

    public string ActorName { get; private set; } = null!;

    public string ModuleName { get; private set; } = null!;

    public string EntityName { get; private set; } = null!;

    public string? EntityId { get; private set; }

    public string Action { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }

    private AuditLog()
    {
    }

    private AuditLog(
        Guid id,
        Guid tenantId,
        Guid? companyId,
        Guid actorId,
        string actorName,
        string moduleName,
        string entityName,
        string? entityId,
        string action,
        DateTimeOffset occurredAt)
        : base(id, tenantId)
    {
        CompanyId = companyId;
        ActorId = actorId;
        ActorName = actorName;
        ModuleName = moduleName;
        EntityName = entityName;
        EntityId = entityId;
        Action = action;
        OccurredAt = occurredAt;
        MarkCreated(actorId, occurredAt);
    }

    public static AuditLog Record(
        Guid tenantId,
        Guid? companyId,
        Guid actorId,
        string actorName,
        string moduleName,
        string entityName,
        string? entityId,
        string action,
        DateTimeOffset occurredAt)
    {
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new DomainException("AUDIT_MODULE_REQUIRED", "Module name is required.");
        }

        if (string.IsNullOrWhiteSpace(entityName))
        {
            throw new DomainException("AUDIT_ENTITY_REQUIRED", "Entity name is required.");
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new DomainException("AUDIT_ACTION_REQUIRED", "Action is required.");
        }

        return new AuditLog(Guid.NewGuid(), tenantId, companyId, actorId, actorName, moduleName, entityName, entityId, action, occurredAt);
    }
}
