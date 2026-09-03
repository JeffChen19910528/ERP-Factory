namespace ERP.Modules.Sales.Application.CommissionPlans.Services;

/// <summary>
/// The runtime integration point SalesOrderClosedCommissionHandler calls to ask "which CommissionPlan,
/// if any, applies to this Salesperson, and how much commission does it compute for this OrderTotal".
/// The decision of which Plan wins, and the tier breakpoints/rates themselves, are always a Rule Engine
/// evaluation - see DefaultCommissionResolver's own doc comment and Sales/README.md's Commission
/// section. Never a hardcoded percentage or breakpoint in Sales.
/// </summary>
public interface ICommissionResolver
{
    Task<CommissionResolution?> ResolveAsync(
        Guid companyId,
        Guid salespersonId,
        string? salespersonCategory,
        decimal orderTotal,
        DateOnly asOfDate,
        CancellationToken cancellationToken = default);
}

public sealed record CommissionResolution(Guid CommissionPlanId, decimal ComputedAmount);
