namespace ERP.Modules.Finance.Application.Bank.Dtos;

/// <summary>A computed read - never stored state, mirrors CashBalanceDto's own "computed, never persisted"
/// convention (docs/specifications/usecases/finance/BankManagement.md, "Bank Balance"). AccountNumber
/// appears masked, identical to BankAccountDto.</summary>
public sealed record BankBalanceDto(Guid BankAccountId, string AccountCode, string AccountName, decimal OpeningBalance, decimal CurrentBalance);

public sealed record BankRegisterLineDto(
    Guid BankTransactionId, string TransactionNumber, Guid BankAccountId, string TransactionType, DateOnly TransactionDate, decimal Amount,
    string Description, string Status);

public sealed record BankRegisterDto(IReadOnlyList<BankRegisterLineDto> Lines, decimal TotalDeposits, decimal TotalWithdrawals, int Count);
