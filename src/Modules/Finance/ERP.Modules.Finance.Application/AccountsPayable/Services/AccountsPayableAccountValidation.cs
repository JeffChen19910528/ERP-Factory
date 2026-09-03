using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using SupplierInvoiceLineInput = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceLineInput;
using SupplierNoteLineInput = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteLineInput;

namespace ERP.Modules.Finance.Application.AccountsPayable.Services;

/// <summary>An AP-local mirror of JournalEntryLineAccountValidation/VoucherLineAccountValidation, not a
/// reuse of either - the real enforcement of Account existence/same-Company/IsPostingAllowed/Active for
/// both a Line's own Account and the header PayableAccountId.</summary>
public static class AccountsPayableAccountValidation
{
    public static async Task<AccountAggregate> ValidateAccountAsync(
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
            throw new BusinessRuleViolationException("ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("ACCOUNT_NOT_ACTIVE", $"Account '{account.AccountCode}' is not Active.");
        }

        return account;
    }

    public static async Task<IReadOnlyList<SupplierInvoiceLineInput>> ValidateAndBuildInvoiceLinesAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<SupplierInvoiceLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var inputs = new List<SupplierInvoiceLineInput>(lines.Count);

        foreach (var line in lines)
        {
            await ValidateAccountAsync(accountRepository, companyId, line.AccountId, cancellationToken);
            inputs.Add(new SupplierInvoiceLineInput(line.AccountId, line.Amount, line.Description));
        }

        return inputs;
    }

    public static async Task<IReadOnlyList<SupplierNoteLineInput>> ValidateAndBuildNoteLinesAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<SupplierNoteLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var inputs = new List<SupplierNoteLineInput>(lines.Count);

        foreach (var line in lines)
        {
            await ValidateAccountAsync(accountRepository, companyId, line.AccountId, cancellationToken);
            inputs.Add(new SupplierNoteLineInput(line.AccountId, line.Amount, line.Description));
        }

        return inputs;
    }
}
