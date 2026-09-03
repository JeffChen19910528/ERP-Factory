namespace ERP.Modules.Reporting.Application.ReportExecutions.Services;

/// <summary>
/// Shared core execution logic used by both the synchronous RunReportCommand path and the
/// Hangfire-invoked async job: resolve the ReportDefinition and provider, validate runtime parameter
/// values, call the provider for data, render through the requested IReportExporter, persist the bytes via
/// IReportResultStorage and transition the ReportExecution's status accordingly. Kept out of the command
/// handler and the job so neither duplicates the other's logic.
/// </summary>
public interface IReportExecutionRunner
{
    /// <summary>Runs the given already-created (Pending) ReportExecution to completion (Completed or Failed) and returns the exported bytes.</summary>
    Task<byte[]> RunAsync(Guid reportExecutionId, CancellationToken cancellationToken = default);
}
