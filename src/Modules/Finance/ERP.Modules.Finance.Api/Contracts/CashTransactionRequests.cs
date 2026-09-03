namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateCashReceiptRequest(
    string TransactionNumber, Guid CashAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record CreateCashPaymentRequest(
    string TransactionNumber, Guid CashAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record CreateCashTransferRequest(
    string TransactionNumber, Guid SourceCashAccountId, Guid DestinationCashAccountId, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description);

public sealed record CreateCashAdjustmentRequest(
    string TransactionNumber, Guid CashAccountId, decimal Amount, bool IsIncrease, DateOnly TransactionDate, Guid FiscalPeriodId,
    string Description, Guid CounterpartAccountId);

public sealed record ReverseCashTransactionRequest(DateOnly ReversalTransactionDate);
