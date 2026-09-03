using ERP.Modules.Finance.Application.Accounts.Dtos;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;

namespace ERP.Modules.Finance.Application.Accounts.Mapping;

public static class AccountMapping
{
    public static AccountDto ToDto(this AccountAggregate account) => new(
        account.Id,
        account.AccountCode,
        account.AccountName,
        account.AccountGroup.ToString(),
        account.AccountCategory.ToString(),
        account.AccountType.ToString(),
        account.ParentAccountId,
        account.IsPostingAllowed,
        account.CurrencyId,
        account.Status.ToString(),
        account.EffectiveDate,
        account.ClosingDate,
        account.Remark);
}
