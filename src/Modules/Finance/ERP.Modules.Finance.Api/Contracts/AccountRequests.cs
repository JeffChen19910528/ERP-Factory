using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateAccountRequest(
    string AccountCode, string AccountName, AccountGroup AccountGroup, AccountCategory AccountCategory, AccountType AccountType,
    Guid? ParentAccountId, bool IsPostingAllowed, Guid? CurrencyId, DateOnly EffectiveDate, string? Remark);

public sealed record UpdateAccountRequest(
    string AccountName, AccountCategory AccountCategory, AccountType AccountType, bool IsPostingAllowed, Guid? CurrencyId,
    string? Remark);

public sealed record ReparentAccountRequest(Guid? NewParentAccountId);
