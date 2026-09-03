using System.Text.Json;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetErrorReport;

/// <summary>
/// Generates the downloadable Error Report artifact (CSV/Excel) listing every failed/duplicate row with
/// its specific error, projected from the same Validation Report data GetValidationReportQuery returns -
/// reuses Reporting Engine's IReportExporter/ReportDataResult/ReportTemplate directly rather than building
/// a second tabular-export mechanism, per the task brief. PDF is intentionally not offered (ExportFileFormat
/// mirrors this restriction for the same "no pagination benefit for a flat error listing" reasoning
/// documented on ExportFileFormat).
/// </summary>
public sealed record GetErrorReportQuery(Guid ImportBatchId, ReportOutputFormat Format) : IQuery<ReportResultFile>;

public sealed class GetErrorReportQueryHandler(IImportBatchRepository importBatchRepository, IReportExporterRegistry exporterRegistry)
    : IRequestHandler<GetErrorReportQuery, ReportResultFile>
{
    public async Task<ReportResultFile> Handle(GetErrorReportQuery request, CancellationToken cancellationToken)
    {
        if (request.Format == ReportOutputFormat.Pdf)
        {
            throw new BusinessRuleViolationException("IMPORT_ERROR_REPORT_FORMAT_UNSUPPORTED", "Error reports may only be downloaded as Csv or Excel.");
        }

        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        if (batch.ValidationReportJson is null)
        {
            throw new BusinessRuleViolationException("IMPORT_BATCH_NOT_VALIDATED", "This import batch has not been validated yet.");
        }

        var report = JsonSerializer.Deserialize<ImportValidationReport>(batch.ValidationReportJson)!;

        var columns = new[] { "RowNumber", "Errors", "DuplicateWithinFile", "DuplicateWithExisting" };
        var rows = report.Rows
            .Where(r => !r.IsValid)
            .Select(r => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["RowNumber"] = r.RowNumber,
                ["Errors"] = string.Join("; ", r.FieldErrors),
                ["DuplicateWithinFile"] = r.IsDuplicateWithinFile,
                ["DuplicateWithExisting"] = r.IsDuplicateWithExisting
            })
            .ToList();

        var data = new ReportDataResult(columns, rows);
        var template = new ReportTemplate(
        [
            new ReportTemplateColumn("RowNumber", "Row", 1),
            new ReportTemplateColumn("Errors", "Errors", 2),
            new ReportTemplateColumn("DuplicateWithinFile", "Duplicate (File)", 3),
            new ReportTemplateColumn("DuplicateWithExisting", "Duplicate (Existing)", 4)
        ]);

        var exporter = exporterRegistry.Get(request.Format);
        var bytes = await exporter.ExportAsync(data, template, $"{batch.EntityKey}-errors", cancellationToken);

        var extension = request.Format == ReportOutputFormat.Excel ? "xlsx" : "csv";
        var contentType = request.Format == ReportOutputFormat.Excel
            ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            : "text/csv";

        return new ReportResultFile(bytes, contentType, $"import-batch-{batch.Id:N}-errors.{extension}");
    }
}
