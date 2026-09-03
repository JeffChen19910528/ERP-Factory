using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Users;

/// <summary>Child entity of User - only User may create/remove instances (aggregate.template.md).</summary>
public sealed class UserCompany : Entity<Guid>
{
    public Guid UserId { get; private set; }

    public Guid CompanyId { get; private set; }

    public bool IsDefault { get; private set; }

    private UserCompany()
    {
    }

    internal UserCompany(Guid userId, Guid companyId, bool isDefault)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        CompanyId = companyId;
        IsDefault = isDefault;
    }

    internal void MakeDefault() => IsDefault = true;

    internal void ClearDefault() => IsDefault = false;
}
