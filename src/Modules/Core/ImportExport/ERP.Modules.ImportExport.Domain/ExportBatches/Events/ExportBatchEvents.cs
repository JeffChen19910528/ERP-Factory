using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ExportBatches.Events;

public sealed record ExportBatchRequested(Guid ExportBatchId, Guid TenantId, string EntityKey, bool IsAsync) : DomainEvent;

public sealed record ExportBatchStarted(Guid ExportBatchId) : DomainEvent;

public sealed record ExportBatchCompleted(Guid ExportBatchId, Guid TenantId, bool IsAsync, string? NotificationRecipient) : DomainEvent;

public sealed record ExportBatchFailed(Guid ExportBatchId, Guid TenantId, bool IsAsync, string? NotificationRecipient, string ErrorMessage) : DomainEvent;
