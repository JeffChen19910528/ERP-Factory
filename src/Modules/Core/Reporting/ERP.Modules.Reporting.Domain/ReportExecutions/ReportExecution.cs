using ERP.Modules.Reporting.Domain.ReportExecutions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Domain.ReportExecutions;

/// <summary>
/// Aggregate Root - one record per run of a ReportDefinition: which definition, resolved parameter
/// values, who ran it, when, its status (Pending -> Running -> Completed/Failed), the requested output
/// format and a reference to the exported result file. Modeled as a separate aggregate rather than an
/// entity under ReportDefinition because executions accumulate independently of and outlive definition
/// edits, are queried/paginated on their own (execution history), and are written by a different actor
/// (a Hangfire background job) than the one that authored the definition - the same "history aggregate is
/// independent of its configuration aggregate" shape Workflow uses for WorkflowInstance vs
/// WorkflowDefinition.
/// </summary>
public sealed class ReportExecution : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<ReportExecutionParameter> _parameters = [];

    public Guid ReportDefinitionId { get; private set; }

    public Guid RequestedBy { get; private set; }

    public string RequestedByName { get; private set; } = null!;

    public DateTimeOffset RequestedAt { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public ReportExecutionStatus Status { get; private set; }

    public ReportOutputFormat OutputFormat { get; private set; }

    public bool IsScheduled { get; private set; }

    /// <summary>Who to notify when this (background/scheduled) execution finishes. Null for synchronous runs, which never notify.</summary>
    public string? NotificationRecipient { get; private set; }

    public string? ResultFileReference { get; private set; }

    public string? ErrorMessage { get; private set; }

    public IReadOnlyCollection<ReportExecutionParameter> Parameters => _parameters.AsReadOnly();

    private ReportExecution()
    {
    }

    private ReportExecution(
        Guid id,
        Guid tenantId,
        Guid reportDefinitionId,
        Guid requestedBy,
        string requestedByName,
        ReportOutputFormat outputFormat,
        bool isScheduled,
        string? notificationRecipient,
        DateTimeOffset requestedAt)
        : base(id, tenantId)
    {
        ReportDefinitionId = reportDefinitionId;
        RequestedBy = requestedBy;
        RequestedByName = requestedByName;
        RequestedAt = requestedAt;
        Status = ReportExecutionStatus.Pending;
        OutputFormat = outputFormat;
        IsScheduled = isScheduled;
        NotificationRecipient = notificationRecipient;
        MarkCreated(requestedBy, requestedAt);
    }

    public static ReportExecution Request(
        Guid tenantId,
        Guid reportDefinitionId,
        Guid requestedBy,
        string requestedByName,
        IReadOnlyDictionary<string, string> parameters,
        ReportOutputFormat outputFormat,
        bool isScheduled,
        string? notificationRecipient,
        DateTimeOffset requestedAt)
    {
        if (string.IsNullOrWhiteSpace(requestedByName))
        {
            throw new DomainException("REPORT_EXECUTION_REQUESTER_REQUIRED", "Report execution requester name is required.");
        }

        var execution = new ReportExecution(Guid.NewGuid(), tenantId, reportDefinitionId, requestedBy, requestedByName, outputFormat, isScheduled, notificationRecipient, requestedAt);

        foreach (var (name, value) in parameters)
        {
            execution._parameters.Add(new ReportExecutionParameter(execution.Id, name, value));
        }

        execution.RaiseDomainEvent(new ReportExecutionRequested(execution.Id, execution.TenantId, execution.ReportDefinitionId, execution.IsScheduled));
        return execution;
    }

    public void Start()
    {
        if (Status != ReportExecutionStatus.Pending)
        {
            throw new BusinessRuleViolationException("REPORT_EXECUTION_INVALID_TRANSITION", "Only a Pending report execution can start running.");
        }

        Status = ReportExecutionStatus.Running;
        StartedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ReportExecutionStarted(Id));
    }

    public void Complete(string resultFileReference)
    {
        if (Status != ReportExecutionStatus.Running)
        {
            throw new BusinessRuleViolationException("REPORT_EXECUTION_INVALID_TRANSITION", "Only a Running report execution can complete.");
        }

        if (string.IsNullOrWhiteSpace(resultFileReference))
        {
            throw new DomainException("REPORT_EXECUTION_RESULT_REFERENCE_REQUIRED", "Report execution result file reference is required to complete.");
        }

        Status = ReportExecutionStatus.Completed;
        ResultFileReference = resultFileReference;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ReportExecutionCompleted(Id, TenantId, IsScheduled, NotificationRecipient));
    }

    public void Fail(string errorMessage)
    {
        if (Status is not (ReportExecutionStatus.Running or ReportExecutionStatus.Pending))
        {
            throw new BusinessRuleViolationException("REPORT_EXECUTION_INVALID_TRANSITION", "Only a Pending or Running report execution can fail.");
        }

        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new DomainException("REPORT_EXECUTION_ERROR_MESSAGE_REQUIRED", "Report execution error message is required to fail.");
        }

        Status = ReportExecutionStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ReportExecutionFailed(Id, TenantId, IsScheduled, NotificationRecipient, errorMessage));
    }
}
