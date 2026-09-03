using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Application.ReportExecutions.Services;

namespace ERP.Modules.Reporting.Infrastructure.Jobs;

/// <summary>Thin Hangfire entry point delegating to the shared IReportExecutionRunner - see IReportExecutionJob's doc comment.</summary>
public sealed class ReportExecutionJob(IReportExecutionRunner runner) : IReportExecutionJob
{
    public async Task RunAsync(Guid reportExecutionId, CancellationToken cancellationToken)
    {
        await runner.RunAsync(reportExecutionId, cancellationToken);
    }
}
