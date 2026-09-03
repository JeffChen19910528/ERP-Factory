using ERP.SharedKernel.Domain;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Supplier.Domain.Suppliers;

public sealed class SupplierContact : Entity<Guid>
{
    public Guid SupplierId { get; private set; }

    public string Name { get; private set; } = null!;

    public string? Title { get; private set; }

    public Email? Email { get; private set; }

    public string? Phone { get; private set; }

    public bool IsPrimary { get; private set; }

    private SupplierContact()
    {
    }

    internal SupplierContact(Guid supplierId, string name, string? title, Email? email, string? phone, bool isPrimary)
        : base(Guid.NewGuid())
    {
        SupplierId = supplierId;
        Name = name;
        Title = title;
        Email = email;
        Phone = phone;
        IsPrimary = isPrimary;
    }

    internal void ClearPrimary() => IsPrimary = false;
}
