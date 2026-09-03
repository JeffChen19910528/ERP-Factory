using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Companies;

/// <summary>Child entity of Company - key/value configuration scoped to the Company (Configuration before Customization - PRODUCT.md).</summary>
public sealed class CompanySetting : Entity<Guid>
{
    public Guid CompanyId { get; private set; }

    public string Key { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private CompanySetting()
    {
    }

    internal CompanySetting(Guid companyId, string key, string value)
        : base(Guid.NewGuid())
    {
        CompanyId = companyId;
        Key = key;
        Value = value;
    }

    internal void UpdateValue(string value) => Value = value;
}
