using ERP.Modules.Reporting.Domain.ReportExecutions;

namespace ERP.Modules.Reporting.Api.Contracts;

public sealed record RunReportRequest(IReadOnlyDictionary<string, string> Parameters, ReportOutputFormat OutputFormat);
