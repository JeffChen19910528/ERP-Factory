using ERP.Modules.Finance.Domain.Accounts.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Accounts;

/// <summary>
/// Aggregate Root. The structural foundation every later Finance feature (Journal, Voucher, General Ledger,
/// AR, AP, Fixed Asset, Financial Closing, Financial Reports) will post against or report on - see
/// docs/specifications/usecases/finance/ChartOfAccounts.md. Self-referencing multi-level tree via nullable
/// <see cref="ParentAccountId"/>, the exact same pattern as Organization's own Department hierarchy
/// (Business Rule 1) - no materialized path/closure table, unlimited depth.
///
/// This sprint introduces no Journal Entry, no AP/AR, no posting logic of any kind (Constraints).
/// <see cref="IsPostingAllowed"/> is declared-only metadata (Business Rule 7) - nothing in this sprint
/// enforces it.
/// </summary>
public sealed class Account : CompanyOwnedAggregateRoot<Guid>
{
    public string AccountCode { get; private set; } = null!;

    public string AccountName { get; private set; } = null!;

    /// <summary>Immutable after Create (Business Rule 3).</summary>
    public AccountGroup AccountGroup { get; private set; }

    /// <summary>Mutable but must stay consistent with <see cref="AccountGroup"/> (Business Rule 4).</summary>
    public AccountCategory AccountCategory { get; private set; }

    /// <summary>Mutable but must stay consistent with <see cref="AccountCategory"/> (Business Rule 16,
    /// Amendment 2026-07-25).</summary>
    public AccountType AccountType { get; private set; }

    /// <summary>Mutable only via <see cref="Reparent"/>, never via <see cref="Update"/> (Constraints).</summary>
    public Guid? ParentAccountId { get; private set; }

    public bool IsPostingAllowed { get; private set; }

    /// <summary>Unset means "functional currency" - a documented convention, not a resolved concrete
    /// default (Business Rule 8).</summary>
    public Guid? CurrencyId { get; private set; }

    public AccountStatus Status { get; private set; }

    public DateOnly EffectiveDate { get; private set; }

    /// <summary>Set only by <see cref="Close"/>.</summary>
    public DateTimeOffset? ClosingDate { get; private set; }

    public string? Remark { get; private set; }

    private Account()
    {
    }

    private Account(
        Guid id, Guid tenantId, Guid companyId, string accountCode, string accountName, AccountGroup accountGroup,
        AccountCategory accountCategory, AccountType accountType, Guid? parentAccountId, bool isPostingAllowed, Guid? currencyId,
        DateOnly effectiveDate, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        AccountCode = accountCode;
        AccountName = accountName;
        AccountGroup = accountGroup;
        AccountCategory = accountCategory;
        AccountType = accountType;
        ParentAccountId = parentAccountId;
        IsPostingAllowed = isPostingAllowed;
        CurrencyId = currencyId;
        Status = AccountStatus.Active;
        EffectiveDate = effectiveDate;
        Remark = remark;
        MarkCreated(createdBy);
    }

    /// <summary>
    /// <paramref name="parentAccountGroup"/> is the caller-supplied AccountGroup of the Account referenced by
    /// <paramref name="parentAccountId"/> (loaded by the Application layer, since the Domain layer never
    /// touches a repository) - required whenever <paramref name="parentAccountId"/> is supplied, checked
    /// against <paramref name="accountGroup"/> per Business Rule 5.
    /// </summary>
    public static Account Create(
        Guid tenantId, Guid companyId, string accountCode, string accountName, AccountGroup accountGroup,
        AccountCategory accountCategory, AccountType accountType, Guid? parentAccountId, AccountGroup? parentAccountGroup,
        bool isPostingAllowed, Guid? currencyId, DateOnly effectiveDate, string? remark, Guid createdBy)
    {
        RequireField(accountCode, "ACCOUNT_CODE_REQUIRED", "Account Code is required.");
        RequireField(accountName, "ACCOUNT_NAME_REQUIRED", "Account Name is required.");

        if (!accountCategory.IsConsistentWith(accountGroup))
        {
            throw new DomainException(
                "ACCOUNT_CATEGORY_GROUP_MISMATCH",
                $"Account Category '{accountCategory}' is not valid for Account Group '{accountGroup}'.");
        }

        if (!accountType.IsConsistentWith(accountCategory))
        {
            throw new DomainException(
                "ACCOUNT_TYPE_CATEGORY_MISMATCH",
                $"Account Type '{accountType}' is not valid for Account Category '{accountCategory}'.");
        }

        if (parentAccountId.HasValue && parentAccountGroup.HasValue && parentAccountGroup.Value != accountGroup)
        {
            throw new BusinessRuleViolationException(
                "ACCOUNT_GROUP_MUST_MATCH_PARENT", "A child Account's Account Group must equal its parent's own Account Group.");
        }

        var account = new Account(
            Guid.NewGuid(), tenantId, companyId, accountCode.Trim().ToUpperInvariant(), accountName.Trim(), accountGroup,
            accountCategory, accountType, parentAccountId, isPostingAllowed, currencyId, effectiveDate, remark?.Trim(), createdBy);

        account.RaiseDomainEvent(new AccountCreated(account.Id, tenantId, companyId, account.AccountCode, accountGroup));

        return account;
    }

    /// <summary>Name/Category/Type/PostingAllowed/CurrencyId/Remark only - AccountCode and AccountGroup are
    /// immutable after Create, and ParentAccountId changes only via <see cref="Reparent"/> (Constraints).</summary>
    public void Update(
        string accountName, AccountCategory accountCategory, AccountType accountType, bool isPostingAllowed, Guid? currencyId,
        string? remark, Guid actorId)
    {
        EnsureNotClosed();

        RequireField(accountName, "ACCOUNT_NAME_REQUIRED", "Account Name is required.");

        if (!accountCategory.IsConsistentWith(AccountGroup))
        {
            throw new DomainException(
                "ACCOUNT_CATEGORY_GROUP_MISMATCH",
                $"Account Category '{accountCategory}' is not valid for Account Group '{AccountGroup}'.");
        }

        if (!accountType.IsConsistentWith(accountCategory))
        {
            throw new DomainException(
                "ACCOUNT_TYPE_CATEGORY_MISMATCH",
                $"Account Type '{accountType}' is not valid for Account Category '{accountCategory}'.");
        }

        AccountName = accountName.Trim();
        AccountCategory = accountCategory;
        AccountType = accountType;
        IsPostingAllowed = isPostingAllowed;
        CurrencyId = currencyId;
        Remark = remark?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new AccountUpdated(Id));
    }

    /// <summary>
    /// <paramref name="newParentAccountGroup"/> is the caller-supplied AccountGroup of the Account referenced
    /// by <paramref name="newParentAccountId"/> - required whenever it is supplied (Business Rule 5). No self
    /// parent (Business Rule 6, mirrors Department.Reparent exactly). Deeper cycle detection is a documented,
    /// unsolved gap mirroring Department's own limitation.
    /// </summary>
    public void Reparent(Guid? newParentAccountId, AccountGroup? newParentAccountGroup, Guid actorId)
    {
        EnsureNotClosed();

        if (newParentAccountId == Id)
        {
            throw new BusinessRuleViolationException("ACCOUNT_CANNOT_BE_OWN_PARENT", "An Account cannot be its own parent.");
        }

        if (newParentAccountId.HasValue && newParentAccountGroup.HasValue && newParentAccountGroup.Value != AccountGroup)
        {
            throw new BusinessRuleViolationException(
                "ACCOUNT_GROUP_MUST_MATCH_PARENT", "A child Account's Account Group must equal its parent's own Account Group.");
        }

        var previousParentAccountId = ParentAccountId;
        ParentAccountId = newParentAccountId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new AccountReparented(Id, previousParentAccountId, newParentAccountId));
    }

    public void Activate(Guid actorId)
    {
        EnsureNotClosed();

        if (Status != AccountStatus.Inactive)
        {
            throw new BusinessRuleViolationException("ACCOUNT_INVALID_TRANSITION", "Only an Inactive Account can be activated.");
        }

        ChangeStatus(AccountStatus.Active, actorId);
    }

    public void Deactivate(Guid actorId)
    {
        EnsureNotClosed();

        if (Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("ACCOUNT_INVALID_TRANSITION", "Only an Active Account can be deactivated.");
        }

        ChangeStatus(AccountStatus.Inactive, actorId);
    }

    /// <summary>Terminal, one-way (Business Rule 9). Sets ClosingDate. A closed Account can never be
    /// Updated/Reparented/Activated/Deactivated/Closed again.</summary>
    public void Close(Guid actorId)
    {
        EnsureNotClosed();

        ClosingDate = DateTimeOffset.UtcNow;
        ChangeStatus(AccountStatus.Closed, actorId);
        RaiseDomainEvent(new AccountClosed(Id, ClosingDate.Value));
    }

    private void ChangeStatus(AccountStatus newStatus, Guid actorId)
    {
        if (Status == newStatus)
        {
            return;
        }

        var previousStatus = Status;
        Status = newStatus;
        MarkUpdated(actorId);
        RaiseDomainEvent(new AccountStatusChanged(Id, previousStatus, newStatus));
    }

    private void EnsureNotClosed()
    {
        if (Status == AccountStatus.Closed)
        {
            throw new BusinessRuleViolationException("ACCOUNT_CLOSED_IMMUTABLE", "A Closed Account is fully immutable.");
        }
    }

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
