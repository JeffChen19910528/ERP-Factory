namespace ERP.Modules.Customer.Domain.Customers;

/// <summary>Enum-backed status per database-standard.md - never use boolean flags.</summary>
public enum CustomerStatus
{
    Draft = 1,
    Active = 2,
    Blocked = 3,
    Inactive = 4,
    Archived = 5
}
