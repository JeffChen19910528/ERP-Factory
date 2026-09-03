namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Sales' own HTTP client contract against the Rule Engine module's public command/query API - never a
/// compile-time reference to Rule Engine's Domain/Application assemblies (module-boundary-standard.md).
/// Mirrors ICustomerPricingRuleEngineService's shape, with two additions Promotion specifically needs:
/// the Equals-only operator set is widened to also include In (for CustomerId(s)/ProductId(s) eligibility
/// lists), and CreateNewVersionAsync + UpdateAsync expose Rule Engine's own RuleDefinition versioning so
/// ActivatePromotionCommandHandler can version a Promotion's mirrored RuleDefinition instead of building a
/// second versioning mechanism in Sales (see Promotion.cs's own doc comment).
/// </summary>
public interface IPromotionRuleEngineService
{
    /// <summary>Creates a Draft RuleDefinition with the given Conditions/Action, then immediately
    /// activates it - used only for a brand-new Promotion Code's first-ever activation (Version 1).</summary>
    Task<Guid> CreateAndActivateRuleAsync(
        string code,
        string name,
        string category,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<PromotionRuleCondition> conditions,
        string actionType,
        string targetField,
        string actionValue,
        CancellationToken cancellationToken = default);

    /// <summary>Rule Engine's own CreateNewVersion: produces a new Draft RuleDefinition with the same
    /// Code, Version + 1, copying the source RuleDefinition's Conditions/Actions verbatim - used when a
    /// later Version (Version &gt; 1) of a Promotion is Activated for the first time, so its Code's version
    /// history lives entirely in Rule Engine.</summary>
    Task<Guid> CreateNewVersionAsync(Guid sourceRuleDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Overwrites a Draft RuleDefinition's Name/Priority/EffectiveFrom/EffectiveTo/Conditions/
    /// Action with this Promotion version's own current values (the newly-versioned RuleDefinition starts
    /// as a verbatim copy of the prior version, which is only correct if nothing changed; Update makes it
    /// reflect whatever the administrator actually edited on the new Promotion Draft).</summary>
    Task UpdateAsync(
        Guid ruleDefinitionId,
        string name,
        string category,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<PromotionRuleCondition> conditions,
        string actionType,
        string targetField,
        string actionValue,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task ArchiveAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task<PromotionEvaluationResult> EvaluateAsync(
        string category,
        IReadOnlyDictionary<string, string> context,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}

/// <summary>Mirrors Rule Engine's own RuleOperator enum only for the comparisons Promotion's mirrored
/// RuleDefinitions ever need (Equals for CustomerCategory/ProductCategory, In for CustomerId(s)/
/// ProductId(s) lists, GreaterThanOrEqual for Quantity vs. a BuyXGetY bundle size) - underlying int values
/// are hardcoded to match RuleOperator's own ordinals rather than referencing Rule Engine's Domain
/// assembly directly (module-boundary-standard.md).</summary>
public enum PromotionRuleOperator
{
    Equals = 1,
    NotEquals = 2,
    GreaterThanOrEqual = 4,
    In = 8
}

public sealed record PromotionRuleCondition(string Field, PromotionRuleOperator Operator, string Value);

public sealed record PromotionRuleActionResult(string ActionType, string TargetField, string Value);

/// <summary>Mirrors Rule Engine's own RuleEvaluationResult shape (Actions merged, Priority-ascending
/// across every matched RuleDefinition) without referencing its assembly.</summary>
public sealed record PromotionEvaluationResult(IReadOnlyCollection<PromotionRuleActionResult> Actions);
