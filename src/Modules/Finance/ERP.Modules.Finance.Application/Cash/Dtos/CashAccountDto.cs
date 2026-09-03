namespace ERP.Modules.Finance.Application.Cash.Dtos;

public sealed record CashAccountDto(
    Guid Id, string AccountCode, string AccountName, string CashAccountType, Guid LinkedGlAccountId, Guid? CurrencyId,
    string? Custodian, decimal OpeningBalance, string Status);
