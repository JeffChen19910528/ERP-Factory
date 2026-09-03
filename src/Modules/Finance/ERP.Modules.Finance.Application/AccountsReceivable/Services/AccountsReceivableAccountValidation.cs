using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using CustomerInvoiceLineInput = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceLineInput;
using CustomerNoteLineInput = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteLineInput;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Services;

/// <summary>An AR-local mirror of AccountsPayableAccountValidation, not a reuse of it - the real
/// enforcement of Account existence/same-Company/IsPostingAllowed/Active for both a Line's own Account and
/// the header ReceivableAccountId.</summary>
public static class AccountsReceivableAccountValidation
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

    public static async Task<IReadOnlyList<CustomerInvoiceLineInput>> ValidateAndBuildInvoiceLinesAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<CustomerInvoiceLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var inputs = new List<CustomerInvoiceLineInput>(lines.Count);

        foreach (var line in lines)
        {
            await ValidateAccountAsync(accountRepository, companyId, line.AccountId, cancellationToken);
            inputs.Add(new CustomerInvoiceLineInput(line.AccountId, line.Amount, line.Description));
        }

        return inputs;
    }

    public static async Task<IReadOnlyList<CustomerNoteLineInput>> ValidateAndBuildNoteLinesAsync(
        IAccountRepository accountRepository, Guid companyId, IReadOnlyCollection<CustomerNoteLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var inputs = new List<CustomerNoteLineInput>(lines.Count);

        foreach (var line in lines)
        {
            await ValidateAccountAsync(accountRepository, companyId, line.AccountId, cancellationToken);
            inputs.Add(new CustomerNoteLineInput(line.AccountId, line.Amount, line.Description));
        }

        return inputs;
    }
}
