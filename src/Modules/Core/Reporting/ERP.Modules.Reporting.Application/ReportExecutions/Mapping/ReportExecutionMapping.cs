using ERP.Modules.Reporting.Application.ReportExecutions.Dtos;
using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Mapping;

public static class ReportExecutionMapping
{
    public static ReportExecutionDto ToDto(this ReportExecution execution) => new(
        execution.Id,
        execution.ReportDefinitionId,
        execution.RequestedBy,
        execution.RequestedByName,
        execution.RequestedAt,
        execution.StartedAt,
        execution.CompletedAt,
        execution.Status.ToString(),
        execution.OutputFormat.ToString(),
        execution.IsScheduled,
        execution.ResultFileReference,
        execution.ErrorMessage,
        execution.Parameters.Select(p => new ReportExecutionParameterDto(p.Name, p.Value)).ToList());
}
