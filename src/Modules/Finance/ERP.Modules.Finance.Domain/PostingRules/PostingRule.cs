using ERP.Modules.Finance.Domain.PostingRules.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.PostingRules;

/// <summary>
/// Aggregate Root. Company-owned, flat - same shape as Bin/WarehouseTask (docs/specifications/usecases/
/// finance/GeneralLedger.md, "Aggregate shapes"). The configurable mapping deciding which two Accounts a
/// business event debits/credits (Business Rule 4) - "never hardcode posting logic" is satisfied
/// structurally: no C# code anywhere names a specific Account for a specific event; every automatic posting
/// resolves its two Accounts by querying this aggregate at posting time. Account existence/Company/
/// IsPostingAllowed/Active validation and the one-Active-rule-per-(EventType,Direction) uniqueness check are
/// the Application layer's own responsibility (both require IAccountRepository/IPostingRuleRepository) - this
/// aggregate only enforces its own internal shape invariants.
/// </summary>
public sealed class PostingRule : CompanyOwnedAggregateRoot<Guid>
{
    public string EventType { get; private set; } = null!;

    /// <summary>Null for event types with no direction concept (e.g. InventoryValuePosted/
    /// InventoryCostAdjusted).</summary>
    public string? Direction { get; private set; }

    public Guid DebitAccountId { get; private set; }

    public Guid CreditAccountId { get; private set; }

    public bool IsActive { get; private set; }

    private PostingRule()
    {
    }

    private PostingRule(
        Guid id, Guid tenantId, Guid companyId, string eventType, string? direction, Guid debitAccountId, Guid creditAccountId,
        Guid createdBy)
        : base(id, tenantId, companyId)
    {
        EventType = eventType;
        Direction = direction;
        DebitAccountId = debitAccountId;
        CreditAccountId = creditAccountId;
        IsActive = true;
        MarkCreated(createdBy);
    }

    public static PostingRule Create(
        Guid tenantId, Guid companyId, string eventType, string? direction, Guid debitAccountId, Guid creditAccountId, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new DomainException("POSTING_RULE_EVENT_TYPE_REQUIRED", "Event Type is required.");
        }

        if (debitAccountId == Guid.Empty || creditAccountId == Guid.Empty)
        {
            throw new DomainException("POSTING_RULE_ACCOUNTS_REQUIRED", "Both a Debit Account and a Credit Account are required.");
        }

        if (debitAccountId == creditAccountId)
        {
            throw new BusinessRuleViolationException(
                "POSTING_RULE_ACCOUNTS_MUST_DIFFER", "The Debit Account and Credit Account of a Posting Rule must be different Accounts.");
        }

        var rule = new PostingRule(
            Guid.NewGuid(), tenantId, companyId, eventType.Trim(), direction?.Trim(), debitAccountId, creditAccountId, createdBy);

        rule.RaiseDomainEvent(new PostingRuleCreated(rule.Id, tenantId, companyId, rule.EventType, rule.Direction));

        return rule;
    }

    public void Update(Guid debitAccountId, Guid creditAccountId, Guid actorId)
    {
        EnsureActive();

        if (debitAccountId == Guid.Empty || creditAccountId == Guid.Empty)
        {
            throw new DomainException("POSTING_RULE_ACCOUNTS_REQUIRED", "Both a Debit Account and a Credit Account are required.");
        }

        if (debitAccountId == creditAccountId)
        {
            throw new BusinessRuleViolationException(
                "POSTING_RULE_ACCOUNTS_MUST_DIFFER", "The Debit Account and Credit Account of a Posting Rule must be different Accounts.");
        }

        DebitAccountId = debitAccountId;
        CreditAccountId = creditAccountId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PostingRuleUpdated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        EnsureActive();

        IsActive = false;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PostingRuleDeactivated(Id));
    }

    private void EnsureActive()
    {
        if (!IsActive)
        {
            throw new BusinessRuleViolationException("POSTING_RULE_INACTIVE", "An inactive Posting Rule can no longer be modified.");
        }
    }
}
