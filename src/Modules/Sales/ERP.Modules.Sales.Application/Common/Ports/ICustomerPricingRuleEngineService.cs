namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Sales' own HTTP client contract against the Rule Engine module's public command/query API
/// (`/api/v1/core/rule-definitions`, `/api/v1/core/rule-engine/evaluate`) - never a compile-time
/// reference to Rule Engine's Domain/Application assemblies (module-boundary-standard.md). This is the
/// cross-module *command* call this feature's design review specifically asked to look for (mirroring
/// IWorkflowService.StartApprovalAsync's shape) rather than only a read: ActivateCustomerPriceCommandHandler
/// uses CreateEqualsRuleAsync + ActivateAsync to make Rule Engine hold a live, versioned mirror of the
/// CustomerPrice's own override, and DefaultCustomerPricingResolver uses EvaluateAsync at order-line-pricing
/// time to ask Rule Engine which (if any) matching override should win. See Sales/README.md's Customer
/// Pricing section for the full rationale.
/// </summary>
public interface ICustomerPricingRuleEngineService
{
    /// <summary>Creates a Draft RuleDefinition whose Conditions are given verbatim (CustomerId/ProductId/
    /// CurrencyId Equals-comparisons, plus a Quantity GreaterThanOrEqual-comparison against the
    /// originating CustomerPrice's MinQuantity tier), then immediately activates it - returns the new
    /// RuleDefinition's Id so the caller can record it on the originating CustomerPrice via
    /// AttachRuleDefinition.</summary>
    Task<Guid> CreateAndActivateRuleAsync(
        string code,
        string name,
        string category,
        int priority,
        DateOnly? effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<CustomerPricingRuleCondition> conditions,
        string actionType,
        string targetField,
        string actionValue,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task ArchiveAsync(Guid ruleDefinitionId, CancellationToken cancellationToken = default);

    Task<CustomerPricingEvaluationResult> EvaluateAsync(
        string category,
        IReadOnlyDictionary<string, string> context,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}

/// <summary>Mirrors Rule Engine's own RuleOperator enum only for the two comparisons this feature's
/// mirrored RuleDefinitions ever need (Equals for CustomerId/ProductId/CurrencyId, GreaterThanOrEqual for
/// Quantity vs. MinQuantity) - underlying int values (1/4) are hardcoded to match RuleOperator's own
/// ordinals rather than referencing Rule Engine's Domain assembly directly (module-boundary-standard.md).
/// See HttpCustomerPricingRuleEngineService for where these values are translated into the wire payload.</summary>
public enum CustomerPricingRuleOperator
{
    Equals = 1,
    GreaterThanOrEqual = 4
}

public sealed record CustomerPricingRuleCondition(string Field, CustomerPricingRuleOperator Operator, string Value);

public sealed record CustomerPricingRuleActionResult(string ActionType, string TargetField, string Value);

/// <summary>Mirrors Rule Engine's own RuleEvaluationResult shape (Actions merged, Priority-ascending
/// across every matched RuleDefinition) without referencing its assembly.</summary>
public sealed record CustomerPricingEvaluationResult(IReadOnlyCollection<CustomerPricingRuleActionResult> Actions);
