using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Application.SalesOrders.Services;

/// <summary>Default (hardcoded) implementation of docs/rules/sales/discount.rule.md's ceiling checks -
/// see IDiscountPolicyEvaluator's doc comment for what is and is not covered.</summary>
public sealed class DefaultDiscountPolicyEvaluator : IDiscountPolicyEvaluator
{
    private const decimal MaxLineDiscount = 30m;
    private const decimal MaxDocumentDiscount = 20m;
    private const decimal MaxCombinedDiscount = 35m;

    public void Evaluate(string? customerCategory, decimal lineDiscountPercentage, decimal documentDiscountPercentage)
    {
        if (lineDiscountPercentage > MaxLineDiscount)
        {
            throw new BusinessRuleViolationException(
                "DISCOUNT_CEILING_EXCEEDED", $"Line discount {lineDiscountPercentage}% exceeds the maximum of {MaxLineDiscount}%.");
        }

        if (documentDiscountPercentage > MaxDocumentDiscount)
        {
            throw new BusinessRuleViolationException(
                "DISCOUNT_CEILING_EXCEEDED", $"Document discount {documentDiscountPercentage}% exceeds the maximum of {MaxDocumentDiscount}%.");
        }

        var combined = lineDiscountPercentage + documentDiscountPercentage;
        if (combined > MaxCombinedDiscount)
        {
            throw new BusinessRuleViolationException(
                "DISCOUNT_CEILING_EXCEEDED", $"Combined discount {combined}% exceeds the maximum of {MaxCombinedDiscount}%.");
        }

        var categoryCeiling = customerCategory switch
        {
            "Standard" => 10m,
            "VIP" => 20m,
            _ => (decimal?)null
        };

        if (categoryCeiling is { } ceiling && lineDiscountPercentage > ceiling)
        {
            throw new BusinessRuleViolationException(
                "DISCOUNT_CEILING_EXCEEDED",
                $"Line discount {lineDiscountPercentage}% exceeds the {ceiling}% ceiling for customer category '{customerCategory}'.");
        }
    }
}
