using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Vouchers.Events;

public sealed record VoucherCreated(Guid VoucherId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, decimal TotalDebit) : DomainEvent;

public sealed record VoucherSubmitted(Guid VoucherId) : DomainEvent;

public sealed record VoucherWorkflowInstanceAttached(Guid VoucherId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record VoucherPosted(Guid VoucherId, Guid JournalEntryId) : DomainEvent;

public sealed record VoucherRejected(Guid VoucherId, string Reason) : DomainEvent;

public sealed record VoucherReversed(Guid VoucherId, Guid ReversingVoucherId) : DomainEvent;
