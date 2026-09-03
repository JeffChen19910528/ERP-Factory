using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Services;

/// <summary>
/// Export reuses Reporting Engine's own plugin seam instead of inventing a parallel one: an "exportable
/// entity" IS simply an <see cref="IReportDataProvider"/> - GetDataAsync already returns the exact generic
/// tabular ReportDataResult shape a bulk export needs, and any module that already registered a report
/// provider (e.g. the platform's own Core.AuditLog) gets bulk export "for free," the same way Dashboard
/// Framework reused IReportDataProviderRegistry directly rather than duplicating a second registry. A flat
/// (unformatted, unlabeled) ReportTemplate is synthesized here from the provider's own declared schema so
/// the same IReportExporter implementations Reporting Engine already has (Csv/Excel only - see
/// ExportFileFormat's doc comment for why Pdf is excluded) can be reused unchanged.
/// </summary>
public sealed class ExportBatchRunner(
    IExportBatchRepository exportBatchRepository,
    IReportDataProviderRegistry providerRegistry,
    IReportExporterRegistry exporterRegistry,
    Storage.IImportExportFileStorage resultStorage,
    IUnitOfWork unitOfWork) : IExportBatchRunner
{
    public async Task<byte[]> RunAsync(Guid exportBatchId, CancellationToken cancellationToken = default)
    {
        var batch = await exportBatchRepository.GetByIdAsync(exportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ExportBatch", exportBatchId);

        try
        {
            batch.Start();
            exportBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var provider = providerRegistry.Get(batch.EntityKey);
            var schema = await provider.GetSchemaAsync(cancellationToken);

            var parameterValues = batch.Parameters.ToDictionary(p => p.Name, p => p.Value);
            var data = await provider.GetDataAsync(batch.TenantId, parameterValues, cancellationToken);

            var template = new ReportTemplate(schema.Columns
                .Select((c, index) => new ReportTemplateColumn(c.Name, c.DisplayLabel, index + 1))
                .ToList());

            var reportFormat = batch.Format == Domain.ExportBatches.ExportFileFormat.Excel ? ReportOutputFormat.Excel : ReportOutputFormat.Csv;
            var exporter = exporterRegistry.Get(reportFormat);
            var bytes = await exporter.ExportAsync(data, template, batch.EntityKey, cancellationToken);

            var extension = batch.Format == Domain.ExportBatches.ExportFileFormat.Excel ? "xlsx" : "csv";
            var contentType = batch.Format == Domain.ExportBatches.ExportFileFormat.Excel
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                : "text/csv";
            var fileName = $"{batch.EntityKey}-{batch.Id:N}.{extension}";

            var reference = await resultStorage.SaveArtifactAsync(batch.TenantId, batch.Id, fileName, bytes, contentType, cancellationToken);

            batch.Complete(reference);
            exportBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return bytes;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            batch.Fail(ex.Message);
            exportBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }
    }
}
