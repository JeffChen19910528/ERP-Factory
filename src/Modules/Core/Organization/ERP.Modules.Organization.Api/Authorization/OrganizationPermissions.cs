namespace ERP.Modules.Organization.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Organization Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class OrganizationPermissions
{
    public const string OrganizationCompanyActivate = "Organization.Company.Activate";
    public const string OrganizationCompanyCreate = "Organization.Company.Create";
    public const string OrganizationCompanyDelete = "Organization.Company.Delete";
    public const string OrganizationCompanyRead = "Organization.Company.Read";
    public const string OrganizationCompanySuspend = "Organization.Company.Suspend";
    public const string OrganizationCompanyUpdate = "Organization.Company.Update";
    public const string OrganizationDepartmentCreate = "Organization.Department.Create";
    public const string OrganizationDepartmentDelete = "Organization.Department.Delete";
    public const string OrganizationDepartmentRead = "Organization.Department.Read";
    public const string OrganizationDepartmentUpdate = "Organization.Department.Update";
}
