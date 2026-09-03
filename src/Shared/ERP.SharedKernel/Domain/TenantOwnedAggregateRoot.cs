namespace ERP.SharedKernel.Domain;

/// <summary>
/// Aggregate Root owned by a single Tenant. Every query against a derived type
/// must filter by TenantId - cross-tenant access is prohibited (database-standard.md).
/// </summary>
public abstract class TenantOwnedAggregateRoot<TId> : AggregateRoot<TId>
    where TId : notnull
{
    public Guid TenantId { get; protected set; }

    protected TenantOwnedAggregateRoot()
    {
    }

    protected TenantOwnedAggregateRoot(TId id, Guid tenantId)
        : base(id)
    {
        TenantId = tenantId;
    }
}
