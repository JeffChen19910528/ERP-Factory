using ERP.Modules.Sales.Domain.Promotions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.Promotions;

/// <summary>
/// Aggregate Root - the administratively-managed, human-editable record of a promotional campaign: a
/// Percentage or FixedAmount discount, or a Buy-X-Get-Y free-goods offer, scoped to an optional set of
/// Customers/CustomerCategory and Products/ProductCategory, over a campaign period (EffectiveFrom/
/// EffectiveTo), with a Priority.
///
/// Exactly like CustomerPrice (see CustomerPrice.cs's own doc comment), Promotion is deliberately NOT the
/// runtime decision-maker for "does this promotion apply to this Sales Order line". Activating it
/// mirrors a RuleDefinition in the Rule Engine module (Category "Sales.Promotion"): eligibility scoping
/// becomes Equals/In Conditions, the campaign period is copied onto the RuleDefinition's own
/// EffectiveFrom/EffectiveTo, Priority is copied verbatim, and the discount/free-goods effect becomes a
/// single opaque RuleAction. DefaultPromotionResolver asks Rule Engine's EvaluateRulesQuery which
/// Promotion (if any) wins for a given Sales Order line - never a hardcoded if/else chain in Sales.
///
/// Rule versioning and Priority are deliberately *reused* from Rule Engine rather than rebuilt in Sales:
/// RuleDefinition already has its own Version/CreateNewVersion mechanism and its own Priority field, and
/// ActivateRuleDefinitionCommandHandler already enforces "at most one Active RuleDefinition per Code".
/// Promotion's own Version/CreateNewVersion below exist purely so an administrator has a Draft copy to
/// edit (Promotion.Update is Draft-only, exactly like CustomerPrice.Update) - the actual "only one Active
/// version wins" invariant is Rule Engine's, not re-implemented here. See
/// ActivatePromotionCommandHandler and Sales/README.md's Promotion section for the full write-up.
///
/// Buy-X-Get-Y encoding: RuleAction is an opaque (ActionType, TargetField, Value) triple. This feature
/// uses ActionType "BuyXGetY", TargetField "FreeGoods", Value "{BuyQuantity}:{GetQuantity}" (e.g. "3:1"
/// for "buy 3 get 1 free") - a single action, chosen over two actions because Buy/Get are never
/// meaningful independently of each other (a lone "Get 1" action with no matching "Buy 3" is not a valid
/// promotion), so splitting them risks one being read without the other. See DefaultPromotionResolver for
/// where this Value is parsed back into BuyQuantity/GetQuantity, and SalesOrderLineResolver for how the
/// free-goods effect is actually interpreted and applied to a Sales Order line (as a blended line-level
/// discount percentage, not a second order line, because SalesOrder.AddLine forbids two lines for the
/// same Product and Buy-X-Get-Y's free units are always the same Product as the paid units).
/// </summary>
public sealed class Promotion : CompanyOwnedAggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public PromotionType PromotionType { get; private set; }

    /// <summary>Percentage (0-100 exclusive of 0) for PromotionType.Percentage, or a positive currency
    /// amount for PromotionType.FixedAmount. Null for PromotionType.BuyXGetY.</summary>
    public decimal? DiscountValue { get; private set; }

    /// <summary>"Buy this many..." - populated only for PromotionType.BuyXGetY.</summary>
    public int? BuyQuantity { get; private set; }

    /// <summary>"...get this many free" - populated only for PromotionType.BuyXGetY.</summary>
    public int? GetQuantity { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    /// <summary>Lower evaluates first - copied onto the mirrored RuleDefinition verbatim, exactly like
    /// CustomerPrice.Priority. Reused directly from Rule Engine's own Priority/ordering semantics rather
    /// than a second Priority concept.</summary>
    public int Priority { get; private set; }

    /// <summary>Comma-separated Customer Guids this Promotion is scoped to - empty/null means "not scoped
    /// by specific Customer" (CustomerCategory or nothing may still apply). Stored as a delimited string
    /// rather than a child table because Rule Engine's own "In" Operator already expects a single
    /// delimited Value string - a child table would only earn its keep if Sales needed to query by
    /// individual member independently of Rule Engine, which no requirement asks for.</summary>
    public string? CustomerIdsCsv { get; private set; }

    public string? CustomerCategory { get; private set; }

    /// <summary>Comma-separated Product Guids this Promotion is scoped to - same rationale as CustomerIdsCsv.</summary>
    public string? ProductIdsCsv { get; private set; }

    public string? ProductCategory { get; private set; }

    public PromotionStatus Status { get; private set; }

    /// <summary>Mirrors RuleDefinition.Version - starts at 1, incremented by CreateNewVersion(). Purely a
    /// human-facing audit trail of "which edit of this Code is this"; the runtime "only one Active version
    /// wins" invariant belongs to Rule Engine's own RuleDefinition.Code, not this field.</summary>
    public int Version { get; private set; }

    /// <summary>The Promotion this version was created from, if any - lets ActivatePromotionCommandHandler
    /// find the prior version's RuleDefinitionId so it can call Rule Engine's own CreateNewVersion (rather
    /// than creating an unrelated brand-new RuleDefinition) on first activation of a Version &gt; 1.</summary>
    public Guid? PreviousVersionId { get; private set; }

    /// <summary>Set once this specific Promotion record's first Activate() has created (Version 1) or
    /// versioned-and-updated (Version &gt; 1) a mirrored RuleDefinition in the Rule Engine module.</summary>
    public Guid? RuleDefinitionId { get; private set; }

    public IReadOnlyCollection<Guid> CustomerIds => ParseGuidCsv(CustomerIdsCsv);

    public IReadOnlyCollection<Guid> ProductIds => ParseGuidCsv(ProductIdsCsv);

    private Promotion()
    {
    }

    private Promotion(
        Guid id, Guid tenantId, Guid companyId, string code, string name, PromotionType promotionType,
        decimal? discountValue, int? buyQuantity, int? getQuantity, DateOnly effectiveFrom, DateOnly? effectiveTo,
        int priority, IReadOnlyCollection<Guid> customerIds, string? customerCategory, IReadOnlyCollection<Guid> productIds,
        string? productCategory, int version, Guid? previousVersionId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        PromotionType = promotionType;
        DiscountValue = discountValue;
        BuyQuantity = buyQuantity;
        GetQuantity = getQuantity;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;
        CustomerIdsCsv = ToGuidCsv(customerIds);
        CustomerCategory = customerCategory;
        ProductIdsCsv = ToGuidCsv(productIds);
        ProductCategory = productCategory;
        Status = PromotionStatus.Draft;
        Version = version;
        PreviousVersionId = previousVersionId;
        MarkCreated(createdBy);
    }

    public static Promotion Create(
        Guid tenantId, Guid companyId, string code, string name, PromotionType promotionType, decimal? discountValue,
        int? buyQuantity, int? getQuantity, DateOnly effectiveFrom, DateOnly? effectiveTo, int priority,
        IReadOnlyCollection<Guid>? customerIds, string? customerCategory, IReadOnlyCollection<Guid>? productIds,
        string? productCategory, Guid createdBy)
    {
        ValidateCode(code);
        ValidateName(name);
        ValidateEffect(promotionType, discountValue, buyQuantity, getQuantity);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);

        var promotion = new Promotion(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), promotionType, discountValue,
            buyQuantity, getQuantity, effectiveFrom, effectiveTo, priority, customerIds ?? [], customerCategory?.Trim(),
            productIds ?? [], productCategory?.Trim(), version: 1, previousVersionId: null, createdBy);

        promotion.RaiseDomainEvent(new PromotionCreated(promotion.Id, tenantId, companyId, promotion.Code));
        return promotion;
    }

    public void Update(
        string name, PromotionType promotionType, decimal? discountValue, int? buyQuantity, int? getQuantity,
        DateOnly effectiveFrom, DateOnly? effectiveTo, int priority, IReadOnlyCollection<Guid>? customerIds,
        string? customerCategory, IReadOnlyCollection<Guid>? productIds, string? productCategory, Guid actorId)
    {
        EnsureDraft();
        ValidateName(name);
        ValidateEffect(promotionType, discountValue, buyQuantity, getQuantity);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);

        Name = name.Trim();
        PromotionType = promotionType;
        DiscountValue = discountValue;
        BuyQuantity = buyQuantity;
        GetQuantity = getQuantity;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;
        CustomerIdsCsv = ToGuidCsv(customerIds ?? []);
        CustomerCategory = customerCategory?.Trim();
        ProductIdsCsv = ToGuidCsv(productIds ?? []);
        ProductCategory = productCategory?.Trim();

        MarkUpdated(actorId);
        RaiseDomainEvent(new PromotionUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (PromotionStatus.Draft or PromotionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "Only a Draft or Inactive promotion can become Active.");
        }

        Status = PromotionStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PromotionActivated(Id, Code, Version, Priority));
    }

    /// <summary>Called by ActivatePromotionCommandHandler once Rule Engine has confirmed the mirrored
    /// RuleDefinition exists and is Active - mirrors CustomerPrice.AttachRuleDefinition exactly.</summary>
    public void AttachRuleDefinition(Guid ruleDefinitionId, Guid actorId)
    {
        if (Status != PromotionStatus.Active)
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "A rule definition can only be attached to an Active promotion.");
        }

        RuleDefinitionId = ruleDefinitionId;
        MarkUpdated(actorId);
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != PromotionStatus.Active)
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "Only an Active promotion can become Inactive.");
        }

        Status = PromotionStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PromotionDeactivated(Id));
    }

    public void Expire(Guid actorId)
    {
        if (Status is not (PromotionStatus.Active or PromotionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "Only an Active or Inactive promotion can Expire.");
        }

        Status = PromotionStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PromotionExpired(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status is not (PromotionStatus.Inactive or PromotionStatus.Expired))
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "Only an Inactive or Expired promotion can be archived.");
        }

        Status = PromotionStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new PromotionArchived(Id));
    }

    /// <summary>Produces a new Draft Promotion with the same Code, Version + 1, copying every field -
    /// mirrors RuleDefinition.CreateNewVersion exactly. The new Draft is then free to Update() before its
    /// own first Activate() call, which is what makes "editing an Active Promotion" possible without a
    /// second, Sales-owned versioning mechanism (see this class's own doc comment).</summary>
    public Promotion CreateNewVersion(Guid actorId)
    {
        if (Status is not (PromotionStatus.Active or PromotionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("PROMOTION_INVALID_TRANSITION", "A new version can only be created from an Active or Inactive promotion.");
        }

        var newVersion = new Promotion(
            Guid.NewGuid(), TenantId, CompanyId, Code, Name, PromotionType, DiscountValue, BuyQuantity, GetQuantity,
            EffectiveFrom, EffectiveTo, Priority, CustomerIds, CustomerCategory, ProductIds, ProductCategory,
            Version + 1, previousVersionId: Id, actorId);

        RaiseDomainEvent(new PromotionNewVersionCreated(Id, newVersion.Id, Code, newVersion.Version));
        return newVersion;
    }

    public bool IsUsable(DateOnly asOf) =>
        Status == PromotionStatus.Active && EffectiveFrom <= asOf && (EffectiveTo == null || EffectiveTo >= asOf);

    private void EnsureDraft()
    {
        if (Status != PromotionStatus.Draft)
        {
            throw new BusinessRuleViolationException("PROMOTION_NOT_DRAFT", "Only a Draft promotion can be edited.");
        }
    }

    private static void ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PROMOTION_CODE_REQUIRED", "Promotion code is required.");
        }
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("PROMOTION_NAME_REQUIRED", "Promotion name is required.");
        }
    }

    private static void ValidateEffect(PromotionType promotionType, decimal? discountValue, int? buyQuantity, int? getQuantity)
    {
        switch (promotionType)
        {
            case PromotionType.Percentage:
                if (discountValue is not (> 0 and <= 100))
                {
                    throw new DomainException("PROMOTION_DISCOUNT_VALUE_INVALID", "A Percentage promotion requires a DiscountValue strictly between 0 and 100.");
                }

                if (buyQuantity is not null || getQuantity is not null)
                {
                    throw new DomainException("PROMOTION_BUY_GET_NOT_ALLOWED", "A Percentage promotion cannot also specify BuyQuantity/GetQuantity.");
                }

                break;

            case PromotionType.FixedAmount:
                if (discountValue is not (> 0))
                {
                    throw new DomainException("PROMOTION_DISCOUNT_VALUE_INVALID", "A FixedAmount promotion requires a positive DiscountValue.");
                }

                if (buyQuantity is not null || getQuantity is not null)
                {
                    throw new DomainException("PROMOTION_BUY_GET_NOT_ALLOWED", "A FixedAmount promotion cannot also specify BuyQuantity/GetQuantity.");
                }

                break;

            case PromotionType.BuyXGetY:
                if (buyQuantity is not (> 0) || getQuantity is not (> 0))
                {
                    throw new DomainException("PROMOTION_BUY_GET_REQUIRED", "A BuyXGetY promotion requires positive BuyQuantity and GetQuantity.");
                }

                if (discountValue is not null)
                {
                    throw new DomainException("PROMOTION_DISCOUNT_VALUE_NOT_ALLOWED", "A BuyXGetY promotion cannot also specify a DiscountValue.");
                }

                break;

            default:
                throw new DomainException("PROMOTION_TYPE_INVALID", "Unknown promotion type.");
        }
    }

    private static void ValidateEffectiveRange(DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveTo is { } to && to < effectiveFrom)
        {
            throw new DomainException("PROMOTION_EFFECTIVE_RANGE_INVALID", "Effective-to date cannot be before effective-from date.");
        }
    }

    private static void ValidatePriority(int priority)
    {
        if (priority < 0)
        {
            throw new DomainException("PROMOTION_PRIORITY_INVALID", "Priority cannot be negative.");
        }
    }

    private static string? ToGuidCsv(IReadOnlyCollection<Guid> ids) =>
        ids.Count == 0 ? null : string.Join(',', ids.Select(id => id.ToString()));

    private static IReadOnlyCollection<Guid> ParseGuidCsv(string? csv) =>
        string.IsNullOrWhiteSpace(csv) ? [] : csv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray();
}
