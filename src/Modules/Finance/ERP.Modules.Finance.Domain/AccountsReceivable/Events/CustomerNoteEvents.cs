using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.AccountsReceivable.Events;

public sealed record CustomerNoteCreated(Guid CustomerNoteId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalAmount) : DomainEvent;

public sealed record CustomerNoteSubmitted(Guid CustomerNoteId) : DomainEvent;

public sealed record CustomerNoteWorkflowInstanceAttached(Guid CustomerNoteId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record CustomerNoteApproved(Guid CustomerNoteId, Guid VoucherId) : DomainEvent;

public sealed record CustomerNoteRejected(Guid CustomerNoteId, string Reason) : DomainEvent;
