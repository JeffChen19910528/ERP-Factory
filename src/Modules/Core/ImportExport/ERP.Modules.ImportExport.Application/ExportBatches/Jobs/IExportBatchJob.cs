namespace ERP.Modules.ImportExport.Application.ExportBatches.Jobs;

/// <summary>Hangfire entry point interface - Infrastructure provides the concrete implementation delegating to IExportBatchRunner, matching Reporting Engine's IReportExecutionJob.</summary>
public interface IExportBatchJob
{
    Task RunAsync(Guid exportBatchId, CancellationToken cancellationToken);
}
