using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Cash.Events;

public sealed record CashAccountCreated(Guid CashAccountId, Guid TenantId, Guid CompanyId, Guid LinkedGlAccountId) : DomainEvent;

public sealed record CashAccountActivated(Guid CashAccountId) : DomainEvent;

public sealed record CashAccountDeactivated(Guid CashAccountId) : DomainEvent;

public sealed record CashAccountClosed(Guid CashAccountId) : DomainEvent;

public sealed record CashTransactionCreated(Guid CashTransactionId, Guid TenantId, Guid CompanyId, Guid CashAccountId, decimal Amount) : DomainEvent;

public sealed record CashTransactionSubmitted(Guid CashTransactionId) : DomainEvent;

public sealed record CashTransactionWorkflowInstanceAttached(Guid CashTransactionId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record CashTransactionPosted(Guid CashTransactionId, Guid VoucherId) : DomainEvent;

public sealed record CashTransactionRejected(Guid CashTransactionId, string Reason) : DomainEvent;

public sealed record CashTransactionReversed(Guid CashTransactionId, Guid ReversingCashTransactionId) : DomainEvent;

public sealed record CashReconciliationCreated(Guid CashReconciliationId, Guid TenantId, Guid CompanyId, Guid CashAccountId) : DomainEvent;

public sealed record CashReconciliationCompleted(Guid CashReconciliationId, decimal ClearedBalance) : DomainEvent;

public sealed record CashPeriodClosed(Guid CashPeriodClosingId, Guid CashAccountId, Guid FiscalPeriodId, decimal ClosingBalance) : DomainEvent;
