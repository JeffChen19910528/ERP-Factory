using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Services;

/// <summary>A Tax-Posting-local mirror of ExchangeDifferenceAccountValidation - the real enforcement that a
/// Tax Account Mapping's own Account, or a Tax Settlement's own clearing Account, must exist, belong to the
/// caller's Company, be Active and allow posting.</summary>
public static class TaxAccountValidation
{
    public static async Task<AccountAggregate> ValidateAccountAsync(
        IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new BusinessRuleViolationException("TAX_ACCOUNT_NOT_CONFIGURED", "The configured Tax Account could not be found.");

        if (account.CompanyId != companyId)
        {
            throw new BusinessRuleViolationException("TAX_ACCOUNT_NOT_CONFIGURED", "The configured Tax Account could not be found.");
        }

        if (!account.IsPostingAllowed)
        {
            throw new BusinessRuleViolationException(
                "TAX_ACCOUNT_NOT_CONFIGURED", $"Tax Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("TAX_ACCOUNT_NOT_CONFIGURED", $"Tax Account '{account.AccountCode}' is not Active.");
        }

        return account;
    }
}
