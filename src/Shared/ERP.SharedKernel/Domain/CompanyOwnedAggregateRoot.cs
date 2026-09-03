namespace ERP.SharedKernel.Domain;

/// <summary>
/// Aggregate Root owned by a single Company within a Tenant.
/// </summary>
public abstract class CompanyOwnedAggregateRoot<TId> : TenantOwnedAggregateRoot<TId>
    where TId : notnull
{
    public Guid CompanyId { get; protected set; }

    protected CompanyOwnedAggregateRoot()
    {
    }

    protected CompanyOwnedAggregateRoot(TId id, Guid tenantId, Guid companyId)
        : base(id, tenantId)
    {
        CompanyId = companyId;
    }
}
