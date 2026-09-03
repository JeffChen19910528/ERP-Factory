using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ImportBatches.Events;

public sealed record ImportBatchUploaded(Guid ImportBatchId, Guid TenantId, string EntityKey, string OriginalFileName) : DomainEvent;

public sealed record ImportBatchValidated(Guid ImportBatchId, Guid TenantId, int TotalRowCount, int ValidRowCount, int InvalidRowCount) : DomainEvent;

public sealed record ImportBatchValidationFailed(Guid ImportBatchId, Guid TenantId, string ErrorMessage) : DomainEvent;

public sealed record ImportBatchCommitted(
    Guid ImportBatchId,
    Guid TenantId,
    int CommittedRowCount,
    int FailedRowCount,
    bool IsAsync,
    string NotificationRecipient) : DomainEvent;

public sealed record ImportBatchRolledBack(Guid ImportBatchId, Guid TenantId, int RolledBackRowCount, string NotificationRecipient) : DomainEvent;
