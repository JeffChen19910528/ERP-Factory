using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.AccountsPayable.Events;

public sealed record SupplierInvoiceCreated(Guid SupplierInvoiceId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalAmount) : DomainEvent;

public sealed record SupplierInvoiceSubmitted(Guid SupplierInvoiceId) : DomainEvent;

public sealed record SupplierInvoiceWorkflowInstanceAttached(Guid SupplierInvoiceId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record SupplierInvoiceApproved(Guid SupplierInvoiceId, Guid VoucherId) : DomainEvent;

public sealed record SupplierInvoiceRejected(Guid SupplierInvoiceId, string Reason) : DomainEvent;

public sealed record SupplierInvoiceCancelled(Guid SupplierInvoiceId) : DomainEvent;

public sealed record SupplierInvoicePaymentRecorded(Guid SupplierInvoiceId, decimal Amount, decimal PaidAmount) : DomainEvent;
