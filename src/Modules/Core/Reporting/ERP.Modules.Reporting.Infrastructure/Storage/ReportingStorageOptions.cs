namespace ERP.Modules.Reporting.Infrastructure.Storage;

/// <summary>Bound from configuration section "Reporting:Storage". RootPath defaults to a local folder under the content root - see README's "known gaps" for the cloud/blob-storage follow-up this pass defers.</summary>
public sealed class ReportingStorageOptions
{
    public const string SectionName = "Reporting:Storage";

    public string RootPath { get; set; } = "App_Data/reporting-results";
}
