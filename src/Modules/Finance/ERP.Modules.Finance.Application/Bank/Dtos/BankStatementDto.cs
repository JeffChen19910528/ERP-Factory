namespace ERP.Modules.Finance.Application.Bank.Dtos;

public sealed record BankStatementLineDto(
    Guid Id, DateOnly LineDate, string Description, decimal Amount, string? ExternalReference, Guid? MatchedBankTransactionId,
    string MatchStatus);

public sealed record BankStatementDto(
    Guid Id, Guid BankAccountId, DateOnly StatementDate, DateOnly PeriodStartDate, DateOnly PeriodEndDate, decimal OpeningBalance,
    decimal ClosingBalance, string ImportedFileName, string Status, IReadOnlyList<BankStatementLineDto> Lines);

/// <summary>Result of one Import - reports how many rows were imported vs skipped as within-file duplicates
/// (Business Rule 8), never a hard failure of the whole import for a duplicated line.</summary>
public sealed record ImportBankStatementResultDto(
    Guid BankStatementId, bool WasAlreadyImported, int LinesImported, int LinesSkippedAsDuplicate);
