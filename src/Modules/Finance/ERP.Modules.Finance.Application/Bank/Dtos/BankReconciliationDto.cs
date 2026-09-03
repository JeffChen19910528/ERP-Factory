namespace ERP.Modules.Finance.Application.Bank.Dtos;

public sealed record BankReconciliationLineDto(
    Guid Id, Guid BankStatementLineId, Guid? BankTransactionId, string? MatchType, bool Cleared);

public sealed record BankReconciliationDto(
    Guid Id, Guid BankAccountId, Guid StatementId, decimal OpeningBalance, decimal StatementBalance, string Status,
    IReadOnlyList<BankReconciliationLineDto> Lines);
