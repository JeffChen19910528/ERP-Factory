using ERP.SharedKernel.Domain;

namespace ERP.Modules.Customer.Domain.Customers;

/// <summary>Child entity - a Customer may have multiple Addresses (sales-domain-knowledge.md: "Customer may have multiple Addresses").</summary>
public sealed class CustomerAddress : Entity<Guid>
{
    public Guid CustomerId { get; private set; }

    public CustomerAddressType Type { get; private set; }

    public string Line1 { get; private set; } = null!;

    public string? Line2 { get; private set; }

    public string City { get; private set; } = null!;

    public string? State { get; private set; }

    public string PostalCode { get; private set; } = null!;

    public string CountryCode { get; private set; } = null!;

    public bool IsPrimary { get; private set; }

    private CustomerAddress()
    {
    }

    internal CustomerAddress(
        Guid customerId, CustomerAddressType type, string line1, string? line2, string city, string? state,
        string postalCode, string countryCode, bool isPrimary)
        : base(Guid.NewGuid())
    {
        CustomerId = customerId;
        Type = type;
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
