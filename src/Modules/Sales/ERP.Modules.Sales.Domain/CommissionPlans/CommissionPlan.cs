using ERP.Modules.Sales.Domain.CommissionPlans.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.CommissionPlans;

/// <summary>
/// Aggregate Root - the administratively-configured template for how much commission a Salesperson (or a
/// category/role of Salespersons) earns on Sales Orders, per docs/specifications/usecases/sales/
/// Commission.md. Mirrors Promotion.cs's own design point-for-point: a CommissionPlan is NOT the runtime
/// decision-maker for "how much commission applies to this closed Sales Order" - Activating it mirrors a
/// RuleDefinition in the Rule Engine module (Category "Sales.Commission"). Eligibility (SalespersonId or
/// SalespersonCategory) becomes Equals/NotEquals Conditions exactly like Promotion's CustomerId/
/// CustomerCategory. The rate-tier breakpoints become one RuleAction per tier (ActionType
/// "CommissionTier", TargetField "Commission:{Code}:Tier{n}", Value "{From}:{To|OPEN}:{Rate}") rather
/// than a single opaque action, because a Plan's tiers are a list, not one scalar - see
/// DefaultCommissionResolver for how the winning Plan's own tiers are recombined from the merged action
/// list Rule Engine returns, and how the bracket amount itself is computed (locally, from breakpoints
/// that always came from Rule Engine - never a hardcoded percentage in Sales).
///
/// Rule versioning/Priority are reused from Rule Engine exactly like Promotion (see Promotion.cs's own
/// doc comment) - CommissionPlan's own Version/CreateNewVersion exist purely so an administrator has a
/// Draft copy to edit; Rule Engine's RuleDefinition.Code-scoped "only one Active version wins" invariant
/// is not re-implemented here.
///
/// SalespersonId has NO existence validation against an Employee/HR record - HR does not exist yet
/// (Phase 9). It is treated as an opaque identifier exactly like SalesOrder.SalespersonId itself; see
/// Commission.md's Constraints section for the explicit, accepted scope limitation.
/// </summary>
public sealed class CommissionPlan : CompanyOwnedAggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    /// <summary>A Plan scoped to exactly one Salesperson - mutually exclusive with SalespersonCategory
    /// (both null means "applies to every Salesperson", mirroring Promotion's own "no eligibility scoped
    /// means always-true" convention).</summary>
    public Guid? SalespersonId { get; private set; }

    /// <summary>A Plan scoped to a Salesperson role/category (e.g. "SeniorRep") rather than one specific
    /// individual - opaque string, no lookup table, same pattern as Promotion.CustomerCategory.</summary>
    public string? SalespersonCategory { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    /// <summary>Lower evaluates first - copied onto the mirrored RuleDefinition verbatim, exactly like
    /// Promotion.Priority. Resolves which Plan wins when more than one Plan's eligibility matches a given
    /// Salesperson (e.g. a Plan scoped to one person and a Plan scoped to that person's category).</summary>
    public int Priority { get; private set; }

    /// <summary>Comma-separated "From:To:Rate" tier encodings - see CommissionRateTier.cs's own doc
    /// comment for the CSV rationale (identical to Promotion.CustomerIdsCsv/ProductIdsCsv).</summary>
    public string TiersCsv { get; private set; } = null!;

    public CommissionPlanStatus Status { get; private set; }

    public int Version { get; private set; }

    public Guid? PreviousVersionId { get; private set; }

    public Guid? RuleDefinitionId { get; private set; }

    /// <summary>Computed, CSV-backed read-only projection of TiersCsv - parsed live on each access
    /// rather than cached, mirroring Promotion.CustomerIds/ProductIds exactly (see their own doc
    /// comment); no EF materialization hook is needed as a result.</summary>
    public IReadOnlyCollection<CommissionRateTier> Tiers =>
        string.IsNullOrWhiteSpace(TiersCsv)
            ? []
            : TiersCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(CommissionRateTier.Parse).OrderBy(t => t.FromAmount).ToArray();

    private CommissionPlan()
    {
    }

    private CommissionPlan(
        Guid id, Guid tenantId, Guid companyId, string code, string name, Guid? salespersonId, string? salespersonCategory,
        DateOnly effectiveFrom, DateOnly? effectiveTo, int priority, IReadOnlyCollection<CommissionRateTier> tiers,
        int version, Guid? previousVersionId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        SalespersonId = salespersonId;
        SalespersonCategory = salespersonCategory;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;
        SetTiers(tiers);
        Status = CommissionPlanStatus.Draft;
        Version = version;
        PreviousVersionId = previousVersionId;
        MarkCreated(createdBy);
    }

    public static CommissionPlan Create(
        Guid tenantId, Guid companyId, string code, string name, Guid? salespersonId, string? salespersonCategory,
        DateOnly effectiveFrom, DateOnly? effectiveTo, int priority, IReadOnlyCollection<CommissionRateTier> tiers, Guid createdBy)
    {
        ValidateCode(code);
        ValidateName(name);
        ValidateEligibility(salespersonId, salespersonCategory);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);
        ValidateTiers(tiers);

        var plan = new CommissionPlan(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), salespersonId,
            salespersonCategory?.Trim(), effectiveFrom, effectiveTo, priority, tiers, version: 1, previousVersionId: null, createdBy);

        plan.RaiseDomainEvent(new CommissionPlanCreated(plan.Id, tenantId, companyId, plan.Code));
        return plan;
    }

    public void Update(
        string name, Guid? salespersonId, string? salespersonCategory, DateOnly effectiveFrom, DateOnly? effectiveTo,
        int priority, IReadOnlyCollection<CommissionRateTier> tiers, Guid actorId)
    {
        EnsureDraft();
        ValidateName(name);
        ValidateEligibility(salespersonId, salespersonCategory);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);
        ValidateTiers(tiers);

        Name = name.Trim();
        SalespersonId = salespersonId;
        SalespersonCategory = salespersonCategory?.Trim();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;
        SetTiers(tiers);

        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionPlanUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (CommissionPlanStatus.Draft or CommissionPlanStatus.Inactive))
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "Only a Draft or Inactive commission plan can become Active.");
        }

        Status = CommissionPlanStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionPlanActivated(Id, Code, Version, Priority));
    }

    /// <summary>Called by ActivateCommissionPlanCommandHandler once Rule Engine has confirmed the
    /// mirrored RuleDefinition exists and is Active - mirrors Promotion.AttachRuleDefinition exactly.</summary>
    public void AttachRuleDefinition(Guid ruleDefinitionId, Guid actorId)
    {
        if (Status != CommissionPlanStatus.Active)
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "A rule definition can only be attached to an Active commission plan.");
        }

        RuleDefinitionId = ruleDefinitionId;
        MarkUpdated(actorId);
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CommissionPlanStatus.Active)
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "Only an Active commission plan can become Inactive.");
        }

        Status = CommissionPlanStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionPlanDeactivated(Id));
    }

    public void Expire(Guid actorId)
    {
        if (Status is not (CommissionPlanStatus.Active or CommissionPlanStatus.Inactive))
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "Only an Active or Inactive commission plan can Expire.");
        }

        Status = CommissionPlanStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CommissionPlanExpired(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status is not (CommissionPlanStatus.Inactive or CommissionPlanStatus.Expired))
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "Only an Inactive or Expired commission plan can be archived.");
        }

        Status = CommissionPlanStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new CommissionPlanArchived(Id));
    }

    /// <summary>Produces a new Draft CommissionPlan with the same Code, Version + 1, copying every field -
    /// mirrors Promotion.CreateNewVersion exactly.</summary>
    public CommissionPlan CreateNewVersion(Guid actorId)
    {
        if (Status is not (CommissionPlanStatus.Active or CommissionPlanStatus.Inactive))
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_INVALID_TRANSITION", "A new version can only be created from an Active or Inactive commission plan.");
        }

        var newVersion = new CommissionPlan(
            Guid.NewGuid(), TenantId, CompanyId, Code, Name, SalespersonId, SalespersonCategory, EffectiveFrom, EffectiveTo,
            Priority, Tiers, Version + 1, previousVersionId: Id, actorId);

        RaiseDomainEvent(new CommissionPlanNewVersionCreated(Id, newVersion.Id, Code, newVersion.Version));
        return newVersion;
    }

    public bool IsUsable(DateOnly asOf) =>
        Status == CommissionPlanStatus.Active && EffectiveFrom <= asOf && (EffectiveTo == null || EffectiveTo >= asOf);

    private void SetTiers(IReadOnlyCollection<CommissionRateTier> tiers) =>
        TiersCsv = string.Join(',', tiers.OrderBy(t => t.FromAmount).Select(t => t.Encode()));

    private void EnsureDraft()
    {
        if (Status != CommissionPlanStatus.Draft)
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_NOT_DRAFT", "Only a Draft commission plan can be edited.");
        }
    }

    private static void ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("COMMISSION_PLAN_CODE_REQUIRED", "Commission plan code is required.");
        }
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("COMMISSION_PLAN_NAME_REQUIRED", "Commission plan name is required.");
        }
    }

    private static void ValidateEligibility(Guid? salespersonId, string? salespersonCategory)
    {
        if (salespersonId is not null && !string.IsNullOrWhiteSpace(salespersonCategory))
        {
            throw new DomainException(
                "COMMISSION_PLAN_ELIGIBILITY_CONFLICT", "A commission plan cannot be scoped to both a specific Salesperson and a SalespersonCategory.");
        }
    }

    private static void ValidateEffectiveRange(DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveTo is { } to && to < effectiveFrom)
        {
            throw new DomainException("COMMISSION_PLAN_EFFECTIVE_RANGE_INVALID", "Effective-to date cannot be before effective-from date.");
        }
    }

    private static void ValidatePriority(int priority)
    {
        if (priority < 0)
        {
            throw new DomainException("COMMISSION_PLAN_PRIORITY_INVALID", "Priority cannot be negative.");
        }
    }

    /// <summary>At least one tier is required; tiers must be contiguous and non-overlapping once sorted
    /// by FromAmount (each tier's FromAmount must equal the previous tier's ToAmount), only the last tier
    /// may be open-ended (ToAmount null), and every RatePercentage must be strictly between 0 and 100.</summary>
    private static void ValidateTiers(IReadOnlyCollection<CommissionRateTier> tiers)
    {
        if (tiers.Count == 0)
        {
            throw new DomainException("COMMISSION_PLAN_TIERS_REQUIRED", "At least one commission rate tier is required.");
        }

        var ordered = tiers.OrderBy(t => t.FromAmount).ToList();

        if (ordered[0].FromAmount < 0)
        {
            throw new DomainException("COMMISSION_PLAN_TIER_RANGE_INVALID", "The first commission tier's FromAmount cannot be negative.");
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            var tier = ordered[i];

            if (tier.RatePercentage is not (> 0 and <= 100))
            {
                throw new DomainException("COMMISSION_PLAN_TIER_RATE_INVALID", "Each commission tier's RatePercentage must be strictly between 0 and 100.");
            }

            var isLast = i == ordered.Count - 1;

            if (!isLast)
            {
                if (tier.ToAmount is not { } to)
                {
                    throw new DomainException("COMMISSION_PLAN_TIER_RANGE_INVALID", "Only the last commission tier may be open-ended.");
                }

                if (to <= tier.FromAmount)
                {
                    throw new DomainException("COMMISSION_PLAN_TIER_RANGE_INVALID", "Each commission tier's ToAmount must be greater than its FromAmount.");
                }

                if (ordered[i + 1].FromAmount != to)
                {
                    throw new DomainException("COMMISSION_PLAN_TIERS_NOT_CONTIGUOUS", "Commission tiers must be contiguous with no gaps or overlaps.");
                }
            }
        }
    }
}
