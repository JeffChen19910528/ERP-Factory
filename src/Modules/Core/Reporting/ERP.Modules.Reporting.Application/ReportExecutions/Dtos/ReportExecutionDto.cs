namespace ERP.Modules.Reporting.Application.ReportExecutions.Dtos;

public sealed record ReportExecutionParameterDto(string Name, string Value);

public sealed record ReportExecutionDto(
    Guid Id,
    Guid ReportDefinitionId,
    Guid RequestedBy,
    string RequestedByName,
    DateTimeOffset RequestedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    string Status,
    string OutputFormat,
    bool IsScheduled,
    string? ResultFileReference,
    string? ErrorMessage,
    IReadOnlyCollection<ReportExecutionParameterDto> Parameters);
