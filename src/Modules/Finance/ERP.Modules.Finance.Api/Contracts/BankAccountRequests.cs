namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateBankAccountRequest(
    string AccountCode, string AccountName, string BankName, string? BranchName, string AccountNumber, string? Iban, string? SwiftCode,
    Guid LinkedGlAccountId, Guid? CurrencyId, decimal OpeningBalance, DateOnly OpeningBalanceDate);

public sealed record UpdateBankAccountRequest(string AccountName, string BankName, string? BranchName, string? SwiftCode);
