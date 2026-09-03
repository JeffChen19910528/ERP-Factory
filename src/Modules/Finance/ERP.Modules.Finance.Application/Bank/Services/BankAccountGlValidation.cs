using ERP.SharedKernel.Exceptions;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Services;

/// <summary>A Bank-local mirror of VoucherLineAccountValidation/CashAccountGlValidation - validates a Chart
/// of Accounts Account reference (a Bank Account's own LinkedGlAccountId, or a Bank Transaction's own
/// CounterpartAccountId) exists in the current Company, allows posting, and is Active
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 1/2).</summary>
public static class BankAccountGlValidation
{
    public static async Task RequirePostableAccountAsync(IAccountRepository accountRepository, Guid companyId, Guid accountId, CancellationToken cancellationToken)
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
    }
}
