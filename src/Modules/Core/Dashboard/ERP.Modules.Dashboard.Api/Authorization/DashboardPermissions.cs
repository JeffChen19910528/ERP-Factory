namespace ERP.Modules.Dashboard.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Dashboard Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class DashboardPermissions
{
    public const string DashboardDefinitionActivate = "Dashboard.Definition.Activate";
    public const string DashboardDefinitionArchive = "Dashboard.Definition.Archive";
    public const string DashboardDefinitionCreate = "Dashboard.Definition.Create";
    public const string DashboardDefinitionDeactivate = "Dashboard.Definition.Deactivate";
    public const string DashboardDefinitionRead = "Dashboard.Definition.Read";
    public const string DashboardDefinitionUpdate = "Dashboard.Definition.Update";
    public const string DashboardWidgetManage = "Dashboard.Widget.Manage";
}
