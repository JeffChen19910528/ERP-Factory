using ERP.Modules.Finance.Domain.Bank.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>
/// Aggregate Root. Company-owned, flat (docs/specifications/usecases/finance/BankManagement.md). Represents
/// one bank account and holds a permanent reference to the Chart of Accounts Account its own Bank
/// Transactions post against (LinkedGlAccountId) - Bank Management never updates General Ledger directly, it
/// only ever supplies this Account reference to a Voucher Line (Business Rule 12). AccountCode/AccountNumber/
/// Iban/LinkedGlAccountId are immutable after Create. AccountNumber must be masked on every read outside the
/// Domain layer (Business Rule 1) - masking itself lives in the Application/DTO layer, this aggregate always
/// exposes the raw value to its own module.
/// </summary>
public sealed class BankAccount : CompanyOwnedAggregateRoot<Guid>
{
    public string AccountCode { get; private set; } = null!;

    public string AccountName { get; private set; } = null!;

    public string BankName { get; private set; } = null!;

    public string? BranchName { get; private set; }

    public string AccountNumber { get; private set; } = null!;

    public string? Iban { get; private set; }

    public string? SwiftCode { get; private set; }

    public Guid LinkedGlAccountId { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public decimal OpeningBalance { get; private set; }

    public DateOnly OpeningBalanceDate { get; private set; }

    public BankAccountStatus Status { get; private set; }

    private BankAccount()
    {
    }

    private BankAccount(
        Guid id, Guid tenantId, Guid companyId, string accountCode, string accountName, string bankName, string? branchName,
        string accountNumber, string? iban, string? swiftCode, Guid linkedGlAccountId, Guid? currencyId, decimal openingBalance,
        DateOnly openingBalanceDate, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        AccountCode = accountCode;
        AccountName = accountName;
        BankName = bankName;
        BranchName = branchName;
        AccountNumber = accountNumber;
        Iban = iban;
        SwiftCode = swiftCode;
        LinkedGlAccountId = linkedGlAccountId;
        CurrencyId = currencyId;
        OpeningBalance = openingBalance;
        OpeningBalanceDate = openingBalanceDate;
        Status = BankAccountStatus.Active;
        MarkCreated(createdBy);
    }

    public static BankAccount Create(
        Guid tenantId, Guid companyId, string accountCode, string accountName, string bankName, string? branchName, string accountNumber,
        string? iban, string? swiftCode, Guid linkedGlAccountId, Guid? currencyId, decimal openingBalance, DateOnly openingBalanceDate,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(accountCode))
        {
            throw new DomainException("BANK_ACCOUNT_CODE_REQUIRED", "A Bank Account Code is required.");
        }

        if (string.IsNullOrWhiteSpace(accountName))
        {
            throw new DomainException("BANK_ACCOUNT_NAME_REQUIRED", "A Bank Account Name is required.");
        }

        if (string.IsNullOrWhiteSpace(bankName))
        {
            throw new DomainException("BANK_ACCOUNT_BANK_NAME_REQUIRED", "A Bank Name is required.");
        }

        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            throw new DomainException("BANK_ACCOUNT_NUMBER_REQUIRED", "An Account Number is required.");
        }

        if (linkedGlAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_ACCOUNT_GL_ACCOUNT_REQUIRED", "A linked General Ledger Account is required.");
        }

        if (openingBalance < 0)
        {
            throw new DomainException("BANK_ACCOUNT_OPENING_BALANCE_INVALID", "Opening Balance cannot be negative.");
        }

        var bankAccount = new BankAccount(
            Guid.NewGuid(), tenantId, companyId, accountCode.Trim(), accountName.Trim(), bankName.Trim(),
            string.IsNullOrWhiteSpace(branchName) ? null : branchName.Trim(), accountNumber.Trim(),
            string.IsNullOrWhiteSpace(iban) ? null : iban.Trim(), string.IsNullOrWhiteSpace(swiftCode) ? null : swiftCode.Trim(),
            linkedGlAccountId, currencyId, openingBalance, openingBalanceDate, createdBy);

        bankAccount.RaiseDomainEvent(new BankAccountCreated(bankAccount.Id, tenantId, companyId, linkedGlAccountId));

        return bankAccount;
    }

    public void Update(string accountName, string bankName, string? branchName, string? swiftCode, Guid actorId)
    {
        EnsureNotClosed();

        if (string.IsNullOrWhiteSpace(accountName))
        {
            throw new DomainException("BANK_ACCOUNT_NAME_REQUIRED", "A Bank Account Name is required.");
        }

        if (string.IsNullOrWhiteSpace(bankName))
        {
            throw new DomainException("BANK_ACCOUNT_BANK_NAME_REQUIRED", "A Bank Name is required.");
        }

        AccountName = accountName.Trim();
        BankName = bankName.Trim();
        BranchName = string.IsNullOrWhiteSpace(branchName) ? null : branchName.Trim();
        SwiftCode = string.IsNullOrWhiteSpace(swiftCode) ? null : swiftCode.Trim();
        MarkUpdated(actorId);
    }

    public void Activate(Guid actorId)
    {
        if (Status != BankAccountStatus.Inactive)
        {
            throw new BusinessRuleViolationException("BANK_ACCOUNT_INVALID_TRANSITION", "Only an Inactive Bank Account can be Activated.");
        }

        Status = BankAccountStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankAccountActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != BankAccountStatus.Active)
        {
            throw new BusinessRuleViolationException("BANK_ACCOUNT_INVALID_TRANSITION", "Only an Active Bank Account can be Deactivated.");
        }

        Status = BankAccountStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankAccountDeactivated(Id));
    }

    public void Close(Guid actorId)
    {
        if (Status == BankAccountStatus.Closed)
        {
            throw new BusinessRuleViolationException("BANK_ACCOUNT_INVALID_TRANSITION", "This Bank Account is already Closed.");
        }

        Status = BankAccountStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankAccountClosed(Id));
    }

    /// <summary>Called by the Application layer before allowing a new Bank Transaction to post against this
    /// Bank Account - Closed/Inactive accounts can never receive a new posting (Business Rule 1).</summary>
    public void EnsurePostingAllowed()
    {
        if (Status != BankAccountStatus.Active)
        {
            throw new BusinessRuleViolationException(
                "BANK_ACCOUNT_NOT_ACTIVE", $"Bank Account '{AccountCode}' is not Active and cannot post a new Bank Transaction.");
        }
    }

    /// <summary>Masks AccountNumber to ****-prefixed, last-4-digits-only (Business Rule 1/Constraints) - the
    /// only place this transformation is defined, called by DTO mapping, never persisted masked.</summary>
    public static string Mask(string accountNumber)
    {
        if (string.IsNullOrEmpty(accountNumber))
        {
            return "****";
        }

        var last4 = accountNumber.Length <= 4 ? accountNumber : accountNumber[^4..];
        return $"****{last4}";
    }

    private void EnsureNotClosed()
    {
        if (Status == BankAccountStatus.Closed)
        {
            throw new BusinessRuleViolationException("BANK_ACCOUNT_CLOSED", "A Closed Bank Account cannot be modified.");
        }
    }
}
