using ERP.Modules.ImportExport.Domain.ExportBatches.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.ImportExport.Domain.ExportBatches;

/// <summary>
/// Aggregate Root - one record per export run, mirroring Reporting Engine's <c>ReportExecution</c> shape
/// exactly (same Pending -> Running -> Completed/Failed lifecycle, same IsAsync/NotificationRecipient
/// pattern). Kept as its own aggregate rather than folded into ImportBatch because export and import are
/// independent operations with independent histories.
/// </summary>
public sealed class ExportBatch : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<ExportBatchParameter> _parameters = [];

    public string EntityKey { get; private set; } = null!;

    public Guid RequestedBy { get; private set; }

    public string RequestedByName { get; private set; } = null!;

    public DateTimeOffset RequestedAt { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public ExportBatchStatus Status { get; private set; }

    public ExportFileFormat Format { get; private set; }

    public bool IsAsync { get; private set; }

    public string? NotificationRecipient { get; private set; }

    public string? ResultFileReference { get; private set; }

    public string? ErrorMessage { get; private set; }

    public IReadOnlyCollection<ExportBatchParameter> Parameters => _parameters.AsReadOnly();

    private ExportBatch()
    {
    }

    private ExportBatch(
        Guid id,
        Guid tenantId,
        string entityKey,
        Guid requestedBy,
        string requestedByName,
        ExportFileFormat format,
        bool isAsync,
        string? notificationRecipient,
        DateTimeOffset requestedAt)
        : base(id, tenantId)
    {
        EntityKey = entityKey;
        RequestedBy = requestedBy;
        RequestedByName = requestedByName;
        RequestedAt = requestedAt;
        Status = ExportBatchStatus.Pending;
        Format = format;
        IsAsync = isAsync;
        NotificationRecipient = notificationRecipient;
        MarkCreated(requestedBy, requestedAt);
    }

    public static ExportBatch Request(
        Guid tenantId,
        string entityKey,
        Guid requestedBy,
        string requestedByName,
        IReadOnlyDictionary<string, string> parameters,
        ExportFileFormat format,
        bool isAsync,
        string? notificationRecipient,
        DateTimeOffset requestedAt)
    {
        if (string.IsNullOrWhiteSpace(entityKey))
        {
            throw new DomainException("EXPORT_BATCH_ENTITY_KEY_REQUIRED", "An export batch must target an entity key.");
        }

        var batch = new ExportBatch(Guid.NewGuid(), tenantId, entityKey, requestedBy, requestedByName, format, isAsync, notificationRecipient, requestedAt);

        foreach (var (name, value) in parameters)
        {
            batch._parameters.Add(new ExportBatchParameter(batch.Id, name, value));
        }

        batch.RaiseDomainEvent(new ExportBatchRequested(batch.Id, batch.TenantId, batch.EntityKey, batch.IsAsync));
        return batch;
    }

    public void Start()
    {
        if (Status != ExportBatchStatus.Pending)
        {
            throw new BusinessRuleViolationException("EXPORT_BATCH_INVALID_TRANSITION", "Only a Pending export batch can start running.");
        }

        Status = ExportBatchStatus.Running;
        StartedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ExportBatchStarted(Id));
    }

    public void Complete(string resultFileReference)
    {
        if (Status != ExportBatchStatus.Running)
        {
            throw new BusinessRuleViolationException("EXPORT_BATCH_INVALID_TRANSITION", "Only a Running export batch can complete.");
        }

        if (string.IsNullOrWhiteSpace(resultFileReference))
        {
            throw new DomainException("EXPORT_BATCH_RESULT_REFERENCE_REQUIRED", "Export batch result file reference is required to complete.");
        }

        Status = ExportBatchStatus.Completed;
        ResultFileReference = resultFileReference;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ExportBatchCompleted(Id, TenantId, IsAsync, NotificationRecipient));
    }

    public void Fail(string errorMessage)
    {
        if (Status is not (ExportBatchStatus.Running or ExportBatchStatus.Pending))
        {
            throw new BusinessRuleViolationException("EXPORT_BATCH_INVALID_TRANSITION", "Only a Pending or Running export batch can fail.");
        }

        if (string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new DomainException("EXPORT_BATCH_ERROR_MESSAGE_REQUIRED", "Export batch error message is required to fail.");
        }

        Status = ExportBatchStatus.Failed;
        ErrorMessage = errorMessage;
        CompletedAt = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ExportBatchFailed(Id, TenantId, IsAsync, NotificationRecipient, errorMessage));
    }
}
