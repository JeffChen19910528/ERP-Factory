namespace ERP.Modules.Reporting.Application.ReportSchedules.Dtos;

public sealed record ReportScheduleParameterDto(string Name, string Value);

public sealed record ReportScheduleDto(
    Guid Id,
    Guid ReportDefinitionId,
    string Name,
    string CronExpression,
    string OutputFormat,
    string RecipientEmail,
    string Status,
    IReadOnlyCollection<ReportScheduleParameterDto> Parameters);
