namespace ERP.Modules.Identity.Domain.Tenants;

/// <summary>Enum-backed status per database-standard.md - never use boolean flags.</summary>
public enum TenantStatus
{
    Active = 1,
    Suspended = 2,
    Archived = 3
}
