using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Domain.ReportSchedules;

/// <summary>
/// Aggregate Root - a recurring, unattended run of a ReportDefinition (a CRON expression, fixed parameter
/// values, output format and recipient). The Application layer registers/unregisters this as a Hangfire
/// recurring job keyed by this aggregate's Id (reusing the existing scheduler already wired into
/// ERP.WebHost/Program.cs - Reporting does not stand up a second scheduler). Soft delete removes the
/// aggregate and the Application layer also removes the corresponding Hangfire recurring job registration.
/// </summary>
public sealed class ReportSchedule : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<ReportScheduleParameter> _parameters = [];

    public Guid ReportDefinitionId { get; private set; }

    public string Name { get; private set; } = null!;

    public string CronExpression { get; private set; } = null!;

    public ReportOutputFormat OutputFormat { get; private set; }

    public string RecipientEmail { get; private set; } = null!;

    public ReportScheduleStatus Status { get; private set; }

    public IReadOnlyCollection<ReportScheduleParameter> Parameters => _parameters.AsReadOnly();

    private ReportSchedule()
    {
    }

    private ReportSchedule(
        Guid id,
        Guid tenantId,
        Guid reportDefinitionId,
        string name,
        string cronExpression,
        ReportOutputFormat outputFormat,
        string recipientEmail,
        Guid createdBy)
        : base(id, tenantId)
    {
        ReportDefinitionId = reportDefinitionId;
        Name = name;
        CronExpression = cronExpression;
        OutputFormat = outputFormat;
        RecipientEmail = recipientEmail;
        Status = ReportScheduleStatus.Active;
        MarkCreated(createdBy);
    }

    public static ReportSchedule Create(
        Guid tenantId,
        Guid reportDefinitionId,
        string name,
        string cronExpression,
        IReadOnlyDictionary<string, string> parameters,
        ReportOutputFormat outputFormat,
        string recipientEmail,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("REPORT_SCHEDULE_NAME_REQUIRED", "Report schedule name is required.");
        }

        ValidateCronExpression(cronExpression);

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            throw new DomainException("REPORT_SCHEDULE_RECIPIENT_REQUIRED", "Report schedule recipient is required.");
        }

        var schedule = new ReportSchedule(Guid.NewGuid(), tenantId, reportDefinitionId, name.Trim(), cronExpression.Trim(), outputFormat, recipientEmail.Trim(), createdBy);

        foreach (var (paramName, value) in parameters)
        {
            schedule._parameters.Add(new ReportScheduleParameter(schedule.Id, paramName, value));
        }

        schedule.RaiseDomainEvent(new ReportScheduleCreated(schedule.Id, schedule.TenantId, schedule.ReportDefinitionId, schedule.CronExpression));
        return schedule;
    }

    public void Update(string name, string cronExpression, IReadOnlyDictionary<string, string> parameters, ReportOutputFormat outputFormat, string recipientEmail, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("REPORT_SCHEDULE_NAME_REQUIRED", "Report schedule name is required.");
        }

        ValidateCronExpression(cronExpression);

        if (string.IsNullOrWhiteSpace(recipientEmail))
        {
            throw new DomainException("REPORT_SCHEDULE_RECIPIENT_REQUIRED", "Report schedule recipient is required.");
        }

        Name = name.Trim();
        CronExpression = cronExpression.Trim();
        OutputFormat = outputFormat;
        RecipientEmail = recipientEmail.Trim();

        _parameters.Clear();
        foreach (var (paramName, value) in parameters)
        {
            _parameters.Add(new ReportScheduleParameter(Id, paramName, value));
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportScheduleUpdated(Id, CronExpression));
    }

    public void Pause(Guid actorId)
    {
        if (Status != ReportScheduleStatus.Active)
        {
            throw new BusinessRuleViolationException("REPORT_SCHEDULE_INVALID_TRANSITION", "Only an Active report schedule can be paused.");
        }

        Status = ReportScheduleStatus.Paused;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportSchedulePaused(Id));
    }

    public void Resume(Guid actorId)
    {
        if (Status != ReportScheduleStatus.Paused)
        {
            throw new BusinessRuleViolationException("REPORT_SCHEDULE_INVALID_TRANSITION", "Only a Paused report schedule can be resumed.");
        }

        Status = ReportScheduleStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportScheduleResumed(Id, CronExpression));
    }

    public void Delete(Guid actorId)
    {
        MarkDeleted(actorId);
        RaiseDomainEvent(new ReportScheduleDeleted(Id));
    }

    private static void ValidateCronExpression(string cronExpression)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
        {
            throw new DomainException("REPORT_SCHEDULE_CRON_REQUIRED", "Report schedule CRON expression is required.");
        }

        // 5-field (minute hour day-of-month month day-of-week) or 6-field (with seconds) CRON, matching Hangfire's Cron helper shape.
        var fieldCount = cronExpression.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        if (fieldCount is not (5 or 6))
        {
            throw new DomainException("REPORT_SCHEDULE_CRON_INVALID", "Report schedule CRON expression must have 5 or 6 whitespace-separated fields.");
        }
    }
}
