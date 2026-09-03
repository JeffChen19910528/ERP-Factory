namespace ERP.Modules.Finance.Application.Budget.Services;

/// <summary>One shared percentage rule for Utilization and Variance, so the two can never drift apart
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules 9-10). A zero Budget denominator
/// yields zero rather than an error, matching the Edge Case that a comparison must never return null or
/// fail.</summary>
public static class BudgetPercentage
{
    private const int PercentageDecimals = 2;
    private const decimal PercentageFactor = 100m;

    public static decimal Of(decimal numerator, decimal budgetDenominator) =>
        budgetDenominator == 0
            ? 0m
            : Math.Round(numerator / budgetDenominator * PercentageFactor, PercentageDecimals, MidpointRounding.AwayFromZero);
}
