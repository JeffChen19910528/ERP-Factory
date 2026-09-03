using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.AccountsReceivable.Events;

public sealed record CustomerInvoiceCreated(Guid CustomerInvoiceId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalAmount) : DomainEvent;

public sealed record CustomerInvoiceSubmitted(Guid CustomerInvoiceId) : DomainEvent;

public sealed record CustomerInvoiceWorkflowInstanceAttached(Guid CustomerInvoiceId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record CustomerInvoiceApproved(Guid CustomerInvoiceId, Guid VoucherId) : DomainEvent;

public sealed record CustomerInvoiceRejected(Guid CustomerInvoiceId, string Reason) : DomainEvent;

public sealed record CustomerInvoiceCancelled(Guid CustomerInvoiceId) : DomainEvent;

public sealed record CustomerInvoiceCollectionRecorded(Guid CustomerInvoiceId, decimal Amount, decimal ReceivedAmount) : DomainEvent;
