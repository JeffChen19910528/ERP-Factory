namespace ERP.Modules.Reporting.Application.ReportSchedules.Services;

/// <summary>Hangfire-invoked entry point for a fired ReportSchedule's recurring job: creates a ReportExecution for the schedule's fixed parameters/output format/recipient and runs it via IReportExecutionRunner.</summary>
public interface IReportScheduleRunner
{
    Task RunAsync(Guid reportScheduleId, CancellationToken cancellationToken);
}
