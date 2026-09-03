namespace ERP.Modules.Finance.Application.Cash.Dtos;

/// <summary>A computed read - never stored state, mirrors GetTrialBalanceQuery's own "computed, never
/// persisted" convention (docs/specifications/usecases/finance/CashManagement.md, "Cash Balance").</summary>
public sealed record CashBalanceDto(Guid CashAccountId, string AccountCode, string AccountName, decimal OpeningBalance, decimal CurrentBalance);

public sealed record CashRegisterLineDto(
    Guid CashTransactionId, string TransactionNumber, Guid CashAccountId, string TransactionType, DateOnly TransactionDate, decimal Amount,
    string Description, string Status);

public sealed record CashRegisterDto(IReadOnlyList<CashRegisterLineDto> Lines, decimal TotalReceipts, decimal TotalPayments, int Count);
