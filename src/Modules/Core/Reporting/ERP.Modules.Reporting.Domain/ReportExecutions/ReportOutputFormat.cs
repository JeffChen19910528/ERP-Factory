namespace ERP.Modules.Reporting.Domain.ReportExecutions;

/// <summary>Closed set of export formats. Every IReportExporter implementation maps to exactly one of these.</summary>
public enum ReportOutputFormat
{
    Csv = 0,
    Excel = 1,
    Pdf = 2
}
