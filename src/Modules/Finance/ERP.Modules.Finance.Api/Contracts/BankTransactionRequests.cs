namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateBankDepositRequest(
    string TransactionNumber, Guid BankAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record CreateBankWithdrawalRequest(
    string TransactionNumber, Guid BankAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record CreateBankTransferRequest(
    string TransactionNumber, Guid SourceBankAccountId, Guid DestinationBankAccountId, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description);

public sealed record CreateBankFeeRequest(
    string TransactionNumber, Guid BankAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record CreateBankInterestRequest(
    string TransactionNumber, Guid BankAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId);

public sealed record ReverseBankTransactionRequest(DateOnly ReversalTransactionDate);
