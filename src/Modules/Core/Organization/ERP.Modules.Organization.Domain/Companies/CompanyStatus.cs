namespace ERP.Modules.Organization.Domain.Companies;

/// <summary>Per specifications/core/Company.md: Draft -> PendingApproval -> Active -> Suspended -> Inactive -> Archived.</summary>
public enum CompanyStatus
{
    Draft = 1,
    PendingApproval = 2,
    Active = 3,
    Suspended = 4,
    Inactive = 5,
    Archived = 6
}
