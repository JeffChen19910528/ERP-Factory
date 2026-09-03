namespace ERP.Modules.Reporting.Application.ReportExecutions.Jobs;

/// <summary>Deterministic Hangfire recurring-job id derivation shared by schedule create/update/delete/register-at-startup.</summary>
public static class ReportScheduleJobKeys
{
    public static string RecurringJobId(Guid reportScheduleId) => $"reporting-schedule-{reportScheduleId}";
}
