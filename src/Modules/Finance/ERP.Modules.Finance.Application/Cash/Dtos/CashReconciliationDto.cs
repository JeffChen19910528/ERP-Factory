namespace ERP.Modules.Finance.Application.Cash.Dtos;

public sealed record CashReconciliationLineDto(Guid Id, Guid CashTransactionId, decimal SignedAmount, bool Cleared);

public sealed record CashReconciliationDto(
    Guid Id, Guid CashAccountId, DateOnly StatementDate, decimal OpeningBalance, decimal StatementBalance, string Status,
    decimal ClearedBalance, IReadOnlyList<CashReconciliationLineDto> Lines);
