using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using JournalEntryLineInput = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryLineInput;

namespace ERP.Modules.Finance.Application.JournalEntries.Services;

/// <summary>The real enforcement of Account.IsPostingAllowed/Status Chart of Accounts' own spec deferred
/// (Business Rule 5, docs/specifications/usecases/finance/GeneralLedger.md,
/// ACCOUNT_NOT_POSTING_ALLOWED/ACCOUNT_NOT_ACTIVE) - shared by CreateJournalEntryCommandHandler and the
/// automatic Inventory event handlers.</summary>
public static class JournalEntryLineAccountValidation
{
    public static async Task<IReadOnlyList<JournalEntryLineInput>> ValidateAndBuildAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<JournalEntryLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var inputs = new List<JournalEntryLineInput>(lines.Count);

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

            inputs.Add(new JournalEntryLineInput(line.AccountId, line.DebitAmount, line.CreditAmount, line.CurrencyId, line.Description));
        }

        return inputs;
    }
}
