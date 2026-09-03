using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Services;

/// <summary>
/// An Exchange-Difference-local mirror of AssetCategoryAccountValidation, not a reuse of it (the same
/// module-local-copy convention every prior Finance sprint applied to its own posting-account validation) -
/// the real enforcement of Business Rule 9: an Exchange Gain/Loss Account must exist, belong to the caller's
/// Company, be Active and allow posting.
///
/// Deliberately does NOT restrict AccountGroup. Different jurisdictions and charts legitimately book exchange
/// differences to an Expense account, a Revenue account, or a single combined "Exchange Difference" account
/// used for both directions - the spec's own Business Rule 9 explicitly allows Gain and Loss to be the same
/// Account. Imposing a Group restriction here would reject valid, commonly-used chart designs.
/// </summary>
public static class ExchangeDifferenceAccountValidation
{
    public static async Task<AccountAggregate> ValidateExchangeAccountAsync(
        IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new BusinessRuleViolationException(
                "EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED", "The configured Exchange Gain/Loss Account could not be found.");

        // Company mismatch is surfaced as the same "not configured" rule rather than a 404, so a caller can
        // never probe another Company's Account ids by comparing error shapes (Risk 7).
        if (account.CompanyId != companyId)
        {
            throw new BusinessRuleViolationException(
                "EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED", "The configured Exchange Gain/Loss Account could not be found.");
        }

        if (!account.IsPostingAllowed)
        {
            throw new BusinessRuleViolationException(
                "EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED", $"Exchange Gain/Loss Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException(
                "EXCHANGE_DIFFERENCE_ACCOUNT_NOT_CONFIGURED", $"Exchange Gain/Loss Account '{account.AccountCode}' is not Active.");
        }

        return account;
    }
}
