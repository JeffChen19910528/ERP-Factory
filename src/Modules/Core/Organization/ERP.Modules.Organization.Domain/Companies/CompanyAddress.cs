using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Companies;

/// <summary>Child entity of Company (specifications/core/Company.md).</summary>
public sealed class CompanyAddress : Entity<Guid>
{
    public Guid CompanyId { get; private set; }

    public string Line1 { get; private set; } = null!;

    public string? Line2 { get; private set; }

    public string City { get; private set; } = null!;

    public string? State { get; private set; }

    public string PostalCode { get; private set; } = null!;

    public string CountryCode { get; private set; } = null!;

    public bool IsPrimary { get; private set; }

    private CompanyAddress()
    {
    }

    internal CompanyAddress(
        Guid companyId, string line1, string? line2, string city, string? state, string postalCode, string countryCode, bool isPrimary)
        : base(Guid.NewGuid())
    {
        CompanyId = companyId;
        Line1 = line1;
        Line2 = line2;
        City = city;
        State = state;
        PostalCode = postalCode;
        CountryCode = countryCode;
        IsPrimary = isPrimary;
    }

    internal void ClearPrimary() => IsPrimary = false;
}
