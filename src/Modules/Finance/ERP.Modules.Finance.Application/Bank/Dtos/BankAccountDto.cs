namespace ERP.Modules.Finance.Application.Bank.Dtos;

/// <summary>AccountNumber is always masked (****-prefixed, last 4 digits only) - Business Rule 1/Constraints:
/// "AccountNumber must never appear un-masked in any list/search DTO"; this single DTO shape is used by both
/// list/search and single-entity detail reads, kept masked in both for simplicity (the spec explicitly
/// allows this).</summary>
public sealed record BankAccountDto(
    Guid Id, string AccountCode, string AccountName, string BankName, string? BranchName, string AccountNumber, string? Iban,
    string? SwiftCode, Guid LinkedGlAccountId, Guid? CurrencyId, decimal OpeningBalance, DateOnly OpeningBalanceDate, string Status);
