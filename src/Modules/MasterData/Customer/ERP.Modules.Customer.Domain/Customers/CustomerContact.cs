using ERP.SharedKernel.Domain;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Customer.Domain.Customers;

/// <summary>Child entity - a Customer may have multiple Contacts (sales-domain-knowledge.md).</summary>
public sealed class CustomerContact : Entity<Guid>
{
    public Guid CustomerId { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Title { get; private set; }

    public Email? Email { get; private set; }

    public string? Phone { get; private set; }

    public bool IsPrimary { get; private set; }

    private CustomerContact()
    {
    }

    internal CustomerContact(Guid customerId, string name, string? title, Email? email, string? phone, bool isPrimary)
        : base(Guid.NewGuid())
    {
        CustomerId = customerId;
        Name = name;
        Title = title;
        Email = email;
        Phone = phone;
        IsPrimary = isPrimary;
    }

    internal void ClearPrimary() => IsPrimary = false;
}
