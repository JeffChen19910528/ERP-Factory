using ERP.Modules.Identity.Domain.Tenants.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Identity.Domain.Tenants;

/// <summary>
/// Tenant is the outermost isolation boundary in the platform - every Company, User and business
/// record belongs to exactly one Tenant. Referenced as a hard dependency by specifications/core/Company.md
/// and specifications/core/User.md but has no dedicated specification file yet; modeled here at the
/// minimum shape those two specs require. Flagged in README as pending formal specification sign-off.
/// </summary>
public sealed class Tenant : AggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public TenantStatus Status { get; private set; }

    private Tenant()
    {
    }

    private Tenant(Guid id, string code, string name, Guid createdBy)
        : base(id)
    {
        Code = code;
        Name = name;
        Status = TenantStatus.Active;
        MarkCreated(createdBy);
    }

    public static Tenant Create(string code, string name, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("TENANT_CODE_REQUIRED", "Tenant code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("TENANT_NAME_REQUIRED", "Tenant name is required.");
        }

        var tenant = new Tenant(Guid.NewGuid(), code.Trim().ToUpperInvariant(), name.Trim(), createdBy);
        tenant.RaiseDomainEvent(new TenantCreated(tenant.Id, tenant.Code, tenant.Name));
        return tenant;
    }

    public void Suspend(Guid actorId)
    {
        if (Status != TenantStatus.Active)
        {
            throw new BusinessRuleViolationException("TENANT_INVALID_TRANSITION", "Only an Active tenant can be suspended.");
        }

        Status = TenantStatus.Suspended;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TenantSuspended(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status != TenantStatus.Suspended)
        {
            throw new BusinessRuleViolationException("TENANT_INVALID_TRANSITION", "Only a Suspended tenant can be activated.");
        }

        Status = TenantStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TenantActivated(Id));
    }
}
