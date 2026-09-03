namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Sales' own HTTP client contract against the Rule Engine module's public command/query API - never a
/// compile-time reference to Rule Engine's Domain/Application assemblies (module-boundary-standard.md).
/// Mirrors IPromotionRuleEngineService's shape exactly, with one difference Commission specifically
/// needs: a CommissionPlan's effect is a *list* of rate-tier actions (Actions), not one opaque
/// (ActionType, TargetField, Value) triple, because a Plan's tiered breakpoints are themselves a list -
/// see CommissionPlan.cs's own doc comment and DefaultCommissionResolver for how the winning Plan's own
/// tiers are recombined from the merged, Priority-ascending action list Rule Engine returns.
/// </summary>
public interface ICommissionRuleEngineService
{
    /// <summary>Creates a Draft RuleDefinition with the given Conditions/Actions, then immediately
    /// activates it - used only for a brand-new CommissionPlan Code's first-ever activation (Version 1).</summary>
    Task<Guid> CreateAndActivateRuleAsync(
        string code,
        string name,
        string category,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<CommissionRuleCondition> conditions,
        IReadOnlyCollection<CommissionRuleActionInput> actions,
        CancellationToken cancellationToken = default);

    /// <summary>Rule Engine's own CreateNewVersion: produces a new Draft RuleDefinition with the same
    /// Code, Version + 1, copying the source RuleDefinition's Conditions/Actions verbatim - used when a
    /// later Version (Version &gt; 1) of a CommissionPlan is Activated for the first time.</summary>
    Task<Guid> CreateNewVersionAsync(Guid sourceRuleDefinitionId, CancellationToken cancellationToken = default);

    /// <summary>Overwrites a Draft RuleDefinition's Name/Priority/EffectiveFrom/EffectiveTo/Conditions/
    /// Actions with this CommissionPlan version's own current values.</summary>
    Task UpdateAsync(
        Guid ruleDefinitionId,
        string name,
        string category,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<CommissionRuleCondition> conditions,
        IReadOnlyCollection<CommissionRuleActionInput> actions,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task ArchiveAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task<CommissionEvaluationResult> EvaluateAsync(
        string category,
        IReadOnlyDictionary<string, string> context,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}

/// <summary>Mirrors Rule Engine's own RuleOperator enum only for the comparisons Commission's mirrored
/// RuleDefinitions ever need (Equals for SalespersonId/SalespersonCategory eligibility, NotEquals for the
/// "always true" fallback) - underlying int values are hardcoded to match RuleOperator's own ordinals
/// rather than referencing Rule Engine's Domain assembly directly (module-boundary-standard.md).</summary>
public enum CommissionRuleOperator
{
    Equals = 1,
    NotEquals = 2
}

public sealed record CommissionRuleCondition(string Field, CommissionRuleOperator Operator, string Value);

public sealed record CommissionRuleActionInput(string ActionType, string TargetField, string Value);

public sealed record CommissionRuleActionResult(string ActionType, string TargetField, string Value);

/// <summary>Mirrors Rule Engine's own RuleEvaluationResult shape (Actions merged, Priority-ascending
/// across every matched RuleDefinition) without referencing its assembly.</summary>
public sealed record CommissionEvaluationResult(IReadOnlyCollection<CommissionRuleActionResult> Actions);
