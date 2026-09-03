using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Bank.Events;

public sealed record BankAccountCreated(Guid BankAccountId, Guid TenantId, Guid CompanyId, Guid LinkedGlAccountId) : DomainEvent;

public sealed record BankAccountActivated(Guid BankAccountId) : DomainEvent;

public sealed record BankAccountDeactivated(Guid BankAccountId) : DomainEvent;

public sealed record BankAccountClosed(Guid BankAccountId) : DomainEvent;

public sealed record BankTransactionCreated(Guid BankTransactionId, Guid TenantId, Guid CompanyId, Guid BankAccountId, decimal Amount) : DomainEvent;

public sealed record BankTransactionSubmitted(Guid BankTransactionId) : DomainEvent;

public sealed record BankTransactionWorkflowInstanceAttached(Guid BankTransactionId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record BankTransactionPosted(Guid BankTransactionId, Guid VoucherId) : DomainEvent;

public sealed record BankTransactionRejected(Guid BankTransactionId, string Reason) : DomainEvent;

public sealed record BankTransactionReversed(Guid BankTransactionId, Guid ReversingBankTransactionId) : DomainEvent;

public sealed record BankStatementImported(Guid BankStatementId, Guid TenantId, Guid CompanyId, Guid BankAccountId) : DomainEvent;

public sealed record BankReconciliationCreated(Guid BankReconciliationId, Guid TenantId, Guid CompanyId, Guid BankAccountId) : DomainEvent;

public sealed record BankReconciliationCompleted(Guid BankReconciliationId, decimal ClearedBalance) : DomainEvent;

public sealed record BankPeriodClosed(Guid BankPeriodClosingId, Guid BankAccountId, Guid FiscalPeriodId, decimal ClosingBalance) : DomainEvent;
