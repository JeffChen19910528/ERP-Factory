namespace ERP.Modules.Reporting.Application.ReportExecutions.Jobs;

/// <summary>
/// Hangfire-invoked entry point for a queued report run. Registered against the existing Hangfire
/// scheduler already wired into ERP.WebHost/Program.cs - Reporting does not stand up a second scheduler,
/// it only enqueues (`IBackgroundJobClient.Enqueue&lt;IReportExecutionJob&gt;(j =&gt; j.RunAsync(id, CancellationToken.None))`)
/// and registers recurring jobs for ReportSchedules the same way.
/// </summary>
public interface IReportExecutionJob
{
    Task RunAsync(Guid reportExecutionId, CancellationToken cancellationToken);
}
