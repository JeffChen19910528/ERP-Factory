using ERP.Modules.Reporting.Application.ReportExecutions.Services;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Services;

public sealed class ReportScheduleRunner(
    IReportScheduleRepository scheduleRepository,
    IReportExecutionRepository executionRepository,
    IReportExecutionRunner executionRunner,
    IUnitOfWork unitOfWork) : IReportScheduleRunner
{
    public async Task RunAsync(Guid reportScheduleId, CancellationToken cancellationToken)
    {
        var schedule = await scheduleRepository.GetByIdAsync(reportScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportSchedule", reportScheduleId);

        if (schedule.Status != ReportScheduleStatus.Active)
        {
            // A Paused schedule's Hangfire recurring job registration lags a moment behind its
            // aggregate state in the worst case (network partition); treat firing while Paused as a no-op.
            return;
        }

        var parameters = schedule.Parameters.ToDictionary(p => p.Name, p => p.Value);

        var execution = ReportExecution.Request(
            schedule.TenantId, schedule.ReportDefinitionId, requestedBy: Guid.Empty, requestedByName: "Scheduler",
            parameters, schedule.OutputFormat, isScheduled: true, notificationRecipient: schedule.RecipientEmail, DateTimeOffset.UtcNow);

        executionRepository.Add(execution);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await executionRunner.RunAsync(execution.Id, cancellationToken);
    }
}
