namespace ERP.Modules.ImportExport.Api.Authorization;

/// <summary>
/// Authorization policy codes used by ImportExport Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class ImportExportPermissions
{
    public const string ImportExportExportRead = "ImportExport.Export.Read";
    public const string ImportExportExportRun = "ImportExport.Export.Run";
    public const string ImportExportImportCommit = "ImportExport.Import.Commit";
    public const string ImportExportImportRead = "ImportExport.Import.Read";
    public const string ImportExportImportRollback = "ImportExport.Import.Rollback";
    public const string ImportExportImportUpload = "ImportExport.Import.Upload";
    public const string ImportExportImportValidate = "ImportExport.Import.Validate";
}
