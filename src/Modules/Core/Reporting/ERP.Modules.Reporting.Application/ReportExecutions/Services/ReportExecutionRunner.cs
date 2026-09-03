using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Services;

public sealed class ReportExecutionRunner(
    IReportExecutionRepository executionRepository,
    IReportDefinitionRepository definitionRepository,
    IReportDataProviderRegistry providerRegistry,
    IReportExporterRegistry exporterRegistry,
    IReportResultStorage resultStorage,
    IUnitOfWork unitOfWork) : IReportExecutionRunner
{
    public async Task<byte[]> RunAsync(Guid reportExecutionId, CancellationToken cancellationToken = default)
    {
        var execution = await executionRepository.GetByIdAsync(reportExecutionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportExecution", reportExecutionId);

        var definition = await definitionRepository.GetByIdAsync(execution.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", execution.ReportDefinitionId);

        try
        {
            execution.Start();
            executionRepository.Update(execution);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var provider = providerRegistry.Get(definition.ProviderKey);
            var schema = await provider.GetSchemaAsync(cancellationToken);

            var parameterValues = execution.Parameters.ToDictionary(p => p.Name, p => p.Value);
            ReportParameterSchemaValidator.ValidateRuntimeValues(schema, parameterValues);

            var data = await provider.GetDataAsync(execution.TenantId, parameterValues, cancellationToken);

            var exporter = exporterRegistry.Get(execution.OutputFormat);
            var bytes = await exporter.ExportAsync(data, definition.Template, definition.Name, cancellationToken);

            var extension = execution.OutputFormat switch
            {
                ReportOutputFormat.Csv => "csv",
                ReportOutputFormat.Excel => "xlsx",
                ReportOutputFormat.Pdf => "pdf",
                _ => "bin"
            };
            var contentType = execution.OutputFormat switch
            {
                ReportOutputFormat.Csv => "text/csv",
                ReportOutputFormat.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ReportOutputFormat.Pdf => "application/pdf",
                _ => "application/octet-stream"
            };
            var fileName = $"{definition.Code}-{execution.Id:N}.{extension}";

            var reference = await resultStorage.SaveAsync(execution.TenantId, execution.Id, fileName, bytes, contentType, cancellationToken);

            execution.Complete(reference);
            executionRepository.Update(execution);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return bytes;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            execution.Fail(ex.Message);
            executionRepository.Update(execution);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }
    }
}
