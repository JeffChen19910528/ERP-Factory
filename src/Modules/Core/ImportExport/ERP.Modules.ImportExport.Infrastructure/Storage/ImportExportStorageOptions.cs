namespace ERP.Modules.ImportExport.Infrastructure.Storage;

/// <summary>
/// Bound from configuration section "ImportExport:Storage". RootPath defaults to a local folder under the
/// content root, outside any web-servable static-file directory (security-standard.md's "Store Outside
/// Web Root" requirement) - same documented multi-instance-deployment gap as Reporting Engine's own
/// FileSystemReportResultStorage (a shared volume, or object storage, is required for more than one Host
/// instance; not solved in this pass).
/// </summary>
public sealed class ImportExportStorageOptions
{
    public const string SectionName = "ImportExport:Storage";

    public string RootPath { get; set; } = "App_Data/importexport-files";

    /// <summary>security-standard.md's "File Size Limit - Configurable" requirement.</summary>
    public long MaxUploadSizeBytes { get; set; } = 20 * 1024 * 1024;
}
