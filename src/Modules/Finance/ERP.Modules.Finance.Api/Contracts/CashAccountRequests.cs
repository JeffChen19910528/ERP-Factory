using CashAccountType = global::ERP.Modules.Finance.Domain.Cash.CashAccountType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateCashAccountRequest(
    string AccountCode, string AccountName, CashAccountType CashAccountType, Guid LinkedGlAccountId, Guid? CurrencyId, string? Custodian,
    decimal OpeningBalance);

public sealed record UpdateCashAccountRequest(string AccountName, string? Custodian);
