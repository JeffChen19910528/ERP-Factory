namespace ERP.Modules.ImportExport.Application.ExportBatches.Services;

/// <summary>The one shared execution core both the synchronous RunExportCommand handler and the Hangfire-invoked job call, mirroring Reporting Engine's IReportExecutionRunner.</summary>
public interface IExportBatchRunner
{
    Task<byte[]> RunAsync(Guid exportBatchId, CancellationToken cancellationToken = default);
}
