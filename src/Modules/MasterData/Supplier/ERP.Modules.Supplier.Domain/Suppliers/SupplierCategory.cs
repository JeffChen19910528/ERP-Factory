namespace ERP.Modules.Supplier.Domain.Suppliers;

/// <summary>Commercial classification per MODULES.md "Vendor Evaluation" - Purchase module reads this to weigh sourcing decisions.</summary>
public enum SupplierCategory
{
    Standard = 1,
    Preferred = 2,
    Strategic = 3,
    Blacklisted = 4
}
