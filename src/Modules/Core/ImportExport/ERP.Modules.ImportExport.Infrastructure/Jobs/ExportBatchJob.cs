using ERP.Modules.ImportExport.Application.ExportBatches.Jobs;
using ERP.Modules.ImportExport.Application.ExportBatches.Services;

namespace ERP.Modules.ImportExport.Infrastructure.Jobs;

/// <summary>Thin Hangfire entry point delegating to the shared IExportBatchRunner - mirrors Reporting Engine's ReportExecutionJob.</summary>
public sealed class ExportBatchJob(IExportBatchRunner runner) : IExportBatchJob
{
    public async Task RunAsync(Guid exportBatchId, CancellationToken cancellationToken)
    {
        await runner.RunAsync(exportBatchId, cancellationToken);
    }
}
