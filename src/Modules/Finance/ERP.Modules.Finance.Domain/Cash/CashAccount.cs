using ERP.Modules.Finance.Domain.Cash.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>
/// Aggregate Root. Company-owned, flat (docs/specifications/usecases/finance/CashManagement.md). Represents
/// one physical or logical store of cash (a till, a bank account, or a Petty Cash imprest fund) and holds a
/// permanent reference to the Chart of Accounts Account its own Cash Transactions post against
/// (LinkedGlAccountId) - Cash never updates General Ledger directly, it only ever supplies this Account
/// reference to a Voucher Line (Business Rule 8). AccountCode/CashAccountType/LinkedGlAccountId are
/// immutable after Create. Custodian is meaningful only for CashAccountType.PettyCash, never validated
/// against a real Employee record since no HR module exists yet - stored as a plain descriptive name.
/// </summary>
public sealed class CashAccount : CompanyOwnedAggregateRoot<Guid>
{
    public string AccountCode { get; private set; } = null!;

    public string AccountName { get; private set; } = null!;

    public CashAccountType CashAccountType { get; private set; }

    public Guid LinkedGlAccountId { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public string? Custodian { get; private set; }

    public decimal OpeningBalance { get; private set; }

    public CashAccountStatus Status { get; private set; }

    private CashAccount()
    {
    }

    private CashAccount(
        Guid id, Guid tenantId, Guid companyId, string accountCode, string accountName, CashAccountType cashAccountType,
        Guid linkedGlAccountId, Guid? currencyId, string? custodian, decimal openingBalance, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        AccountCode = accountCode;
        AccountName = accountName;
        CashAccountType = cashAccountType;
        LinkedGlAccountId = linkedGlAccountId;
        CurrencyId = currencyId;
        Custodian = custodian;
        OpeningBalance = openingBalance;
        Status = CashAccountStatus.Active;
        MarkCreated(createdBy);
    }

    public static CashAccount Create(
        Guid tenantId, Guid companyId, string accountCode, string accountName, CashAccountType cashAccountType, Guid linkedGlAccountId,
        Guid? currencyId, string? custodian, decimal openingBalance, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(accountCode))
        {
            throw new DomainException("CASH_ACCOUNT_CODE_REQUIRED", "A Cash Account Code is required.");
        }

        if (string.IsNullOrWhiteSpace(accountName))
        {
            throw new DomainException("CASH_ACCOUNT_NAME_REQUIRED", "A Cash Account Name is required.");
        }

        if (linkedGlAccountId == Guid.Empty)
        {
            throw new DomainException("CASH_ACCOUNT_GL_ACCOUNT_REQUIRED", "A linked General Ledger Account is required.");
        }

        if (openingBalance < 0)
        {
            throw new DomainException("CASH_ACCOUNT_OPENING_BALANCE_INVALID", "Opening Balance cannot be negative.");
        }

        var cashAccount = new CashAccount(
            Guid.NewGuid(), tenantId, companyId, accountCode.Trim(), accountName.Trim(), cashAccountType, linkedGlAccountId, currencyId,
            string.IsNullOrWhiteSpace(custodian) ? null : custodian.Trim(), openingBalance, createdBy);

        cashAccount.RaiseDomainEvent(new CashAccountCreated(cashAccount.Id, tenantId, companyId, linkedGlAccountId));

        return cashAccount;
    }

    public void Update(string accountName, string? custodian, Guid actorId)
    {
        EnsureNotClosed();

        if (string.IsNullOrWhiteSpace(accountName))
        {
            throw new DomainException("CASH_ACCOUNT_NAME_REQUIRED", "A Cash Account Name is required.");
        }

        AccountName = accountName.Trim();
        Custodian = string.IsNullOrWhiteSpace(custodian) ? null : custodian.Trim();
        MarkUpdated(actorId);
    }

    public void Activate(Guid actorId)
    {
        if (Status != CashAccountStatus.Inactive)
        {
            throw new BusinessRuleViolationException("CASH_ACCOUNT_INVALID_TRANSITION", "Only an Inactive Cash Account can be Activated.");
        }

        Status = CashAccountStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashAccountActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CashAccountStatus.Active)
        {
            throw new BusinessRuleViolationException("CASH_ACCOUNT_INVALID_TRANSITION", "Only an Active Cash Account can be Deactivated.");
        }

        Status = CashAccountStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashAccountDeactivated(Id));
    }

    public void Close(Guid actorId)
    {
        if (Status == CashAccountStatus.Closed)
        {
            throw new BusinessRuleViolationException("CASH_ACCOUNT_INVALID_TRANSITION", "This Cash Account is already Closed.");
        }

        Status = CashAccountStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashAccountClosed(Id));
    }

    /// <summary>Called by the Application layer before allowing a new Cash Transaction to post against this
    /// Cash Account - Closed/Inactive accounts can never receive a new posting (Business Rule 1).</summary>
    public void EnsurePostingAllowed()
    {
        if (Status != CashAccountStatus.Active)
        {
            throw new BusinessRuleViolationException(
                "CASH_ACCOUNT_NOT_ACTIVE", $"Cash Account '{AccountCode}' is not Active and cannot post a new Cash Transaction.");
        }
    }

    private void EnsureNotClosed()
    {
        if (Status == CashAccountStatus.Closed)
        {
            throw new BusinessRuleViolationException("CASH_ACCOUNT_CLOSED", "A Closed Cash Account cannot be modified.");
        }
    }
}
