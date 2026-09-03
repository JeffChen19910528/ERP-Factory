namespace ERP.Modules.Sales.Application.SalesOrders.Services;

/// <summary>
/// Stand-in for docs/rules/sales/discount.rule.md's "Engine: Rule Engine" - no Rule Engine module
/// exists anywhere in this platform yet (verified: no module in src/Modules references one), so this
/// is a plain, swappable Application-layer service implementing only the rule's discount *ceiling*
/// checks (Default Policy: Line max 30%, Document max 20%, Combined max 35%; Decision Rules 001/002:
/// Standard customers max 10%, VIP customers max 20%). It does NOT implement dynamic approval-level
/// routing (Rule 002's "Approval = SalesManager" etc.) - Sales Order already has a single mandatory
/// approval step via Workflow regardless of discount size; routing the *level* of approval based on
/// discount/customer/amount is a materially bigger feature (dynamic Workflow step assignment) and is
/// explicitly deferred, not silently dropped - see the module README.
///
/// Registered behind this interface (rather than called as a static method) specifically so a real
/// Rule Engine module can replace DefaultDiscountPolicyEvaluator later without touching
/// CreateSalesOrderCommandHandler.
/// </summary>
public interface IDiscountPolicyEvaluator
{
    /// <summary>Throws BusinessRuleViolationException (DISCOUNT_CEILING_EXCEEDED) if any ceiling is violated.</summary>
    void Evaluate(string? customerCategory, decimal lineDiscountPercentage, decimal documentDiscountPercentage);
}
