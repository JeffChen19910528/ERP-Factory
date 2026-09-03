namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateBankReconciliationRequest(Guid BankAccountId, Guid StatementId);

public sealed record MatchBankReconciliationLineRequest(Guid BankTransactionId);

public sealed record CreateBankReconciliationAdjustmentRequest(string TransactionNumber, Guid CounterpartAccountId, Guid FiscalPeriodId);

public sealed record CloseBankPeriodRequest(Guid BankAccountId, Guid FiscalPeriodId);
