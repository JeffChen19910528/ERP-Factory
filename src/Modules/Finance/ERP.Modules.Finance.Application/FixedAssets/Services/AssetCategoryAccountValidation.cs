using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Services;

/// <summary>A Fixed-Asset-local mirror of AccountsPayableAccountValidation, not a reuse of it - the real
/// enforcement of Account existence/same-Company/IsPostingAllowed/Active for AssetCategory's own account
/// references (docs/specifications/usecases/finance/FixedAssetManagement.md, Business Rule 5). AssetAccountId
/// additionally requires AccountGroup = Asset (ASSET_CATEGORY_ACCOUNT_NOT_ASSET_GROUP); the two declared-only
/// Depreciation accounts are validated the same Active/IsPostingAllowed way but without the AccountGroup
/// restriction, since a future Depreciation sprint may reasonably use an Expense-group account for
/// DepreciationExpenseAccountId.</summary>
public static class AssetCategoryAccountValidation
{
    public static async Task<AccountAggregate> ValidateAssetAccountAsync(
        IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await ValidatePostingAccountAsync(accountRepository, companyId, accountId, cancellationToken);

        if (account.AccountGroup != AccountGroup.Asset)
        {
            throw new BusinessRuleViolationException(
                "ASSET_CATEGORY_ACCOUNT_NOT_ASSET_GROUP", $"Account '{account.AccountCode}' must belong to the Asset Account Group.");
        }

        return account;
    }

    /// <summary>The Disposal Gain/Loss account (docs/specifications/usecases/finance/FixedAssetManagement.md's
    /// Preconditions section) must be a Revenue or Expense Account - Loss posts as an Expense-group Debit, Gain
    /// posts as a Revenue-group Credit, so any other Group would silently corrupt the books even though it is
    /// same-Company/Active/posting-allowed.</summary>
    public static async Task<AccountAggregate> ValidateGainLossAccountAsync(
        IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await ValidatePostingAccountAsync(accountRepository, companyId, accountId, cancellationToken);

        if (account.AccountGroup is not (AccountGroup.Revenue or AccountGroup.Expense))
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_GAIN_LOSS_ACCOUNT_INVALID_GROUP", $"Account '{account.AccountCode}' must belong to the Revenue or Expense Account Group.");
        }

        return account;
    }

    public static async Task<AccountAggregate> ValidatePostingAccountAsync(
        IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", accountId);

        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Account", accountId);
        }

        if (!account.IsPostingAllowed)
        {
            throw new BusinessRuleViolationException(
                "ASSET_CATEGORY_ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("ASSET_CATEGORY_ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' is not Active.");
        }

        return account;
    }
}
