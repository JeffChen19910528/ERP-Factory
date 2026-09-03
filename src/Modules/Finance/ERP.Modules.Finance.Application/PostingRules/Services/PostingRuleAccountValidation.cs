using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.PostingRules.Services;

/// <summary>Shared by CreatePostingRuleCommandHandler/UpdatePostingRuleCommandHandler - the first real
/// enforcement of Account.IsPostingAllowed/Status Chart of Accounts' own spec deferred (Business Rule 1,
/// docs/specifications/usecases/finance/GeneralLedger.md).</summary>
public static class PostingRuleAccountValidation
{
    public static async Task<AccountAggregate> RequireUsableAccountAsync(
        IAccountRepository accountRepository, Guid accountId, Guid companyId, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", accountId);

        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Account", accountId);
        }

        if (!account.IsPostingAllowed)
        {
            throw new BusinessRuleViolationException("ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("ACCOUNT_NOT_ACTIVE", $"Account '{account.AccountCode}' is not Active.");
        }

        return account;
    }
}
