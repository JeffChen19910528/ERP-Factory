using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using VoucherLineInput = global::ERP.Modules.Finance.Domain.Vouchers.VoucherLineInput;

namespace ERP.Modules.Finance.Application.Vouchers.Services;

/// <summary>A Voucher-local mirror of JournalEntryLineAccountValidation, not a reuse of it - the two features
/// remain independently evolvable even though their Line shapes currently match (docs/specifications/
/// usecases/finance/Voucher.md, Business Rule 3).</summary>
public static class VoucherLineAccountValidation
{
    public static async Task<IReadOnlyList<VoucherLineInput>> ValidateAndBuildAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<VoucherLineRequest> lines, CancellationToken cancellationToken)
    {
        var inputs = new List<VoucherLineInput>(lines.Count);

        foreach (var line in lines)
        {
            var account = await accountRepository.GetByIdAsync(line.AccountId, cancellationToken)
                ?? throw new EntityNotFoundException("Account", line.AccountId);

            if (account.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Account", line.AccountId);
            }

            if (!account.IsPostingAllowed)
            {
                throw new BusinessRuleViolationException("ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' does not allow posting.");
            }

            if (account.Status != AccountStatus.Active)
            {
                throw new BusinessRuleViolationException("ACCOUNT_NOT_ACTIVE", $"Account '{account.AccountCode}' is not Active.");
            }

            inputs.Add(new VoucherLineInput(line.AccountId, line.DebitAmount, line.CreditAmount, line.CurrencyId, line.Description));
        }

        return inputs;
    }
}
