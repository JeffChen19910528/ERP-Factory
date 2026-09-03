using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Api.Contracts;

public sealed record CreateReportScheduleRequest(
    Guid ReportDefinitionId,
    string Name,
    string CronExpression,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat,
    string RecipientEmail);

public sealed record UpdateReportScheduleRequest(
    string Name,
    string CronExpression,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat,
    string RecipientEmail);
