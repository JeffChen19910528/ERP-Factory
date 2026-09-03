using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.AccountsPayable.Events;

public sealed record SupplierNoteCreated(Guid SupplierNoteId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalAmount) : DomainEvent;

public sealed record SupplierNoteSubmitted(Guid SupplierNoteId) : DomainEvent;

public sealed record SupplierNoteWorkflowInstanceAttached(Guid SupplierNoteId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record SupplierNoteApproved(Guid SupplierNoteId, Guid VoucherId) : DomainEvent;

public sealed record SupplierNoteRejected(Guid SupplierNoteId, string Reason) : DomainEvent;
