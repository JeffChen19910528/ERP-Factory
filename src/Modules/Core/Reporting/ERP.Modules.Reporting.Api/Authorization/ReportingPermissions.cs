namespace ERP.Modules.Reporting.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Reporting Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class ReportingPermissions
{
    public const string ReportingDefinitionActivate = "Reporting.Definition.Activate";
    public const string ReportingDefinitionArchive = "Reporting.Definition.Archive";
    public const string ReportingDefinitionCreate = "Reporting.Definition.Create";
    public const string ReportingDefinitionDeactivate = "Reporting.Definition.Deactivate";
    public const string ReportingDefinitionRead = "Reporting.Definition.Read";
    public const string ReportingDefinitionUpdate = "Reporting.Definition.Update";
    public const string ReportingExecutionRead = "Reporting.Execution.Read";
    public const string ReportingExecutionRun = "Reporting.Execution.Run";
    public const string ReportingScheduleCreate = "Reporting.Schedule.Create";
    public const string ReportingScheduleDelete = "Reporting.Schedule.Delete";
    public const string ReportingScheduleRead = "Reporting.Schedule.Read";
    public const string ReportingScheduleUpdate = "Reporting.Schedule.Update";
}
