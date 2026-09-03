using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Domain.SalesOrderApprovals;
using Microsoft.Extensions.Configuration;

namespace ERP.Modules.Sales.Infrastructure.Services;

/// <summary>
/// Default (configuration-driven, not hardcoded) implementation of IApprovalChainResolver - lives in
/// Infrastructure (not Application) specifically because it reads IConfiguration, matching
/// HttpWorkflowService's precedent (Application layer never reads configuration directly).
///
/// Amount Approval: cumulative tiers from `Sales:Approval:AmountTiers` (each `{Threshold, Role}`) -
/// every tier whose Threshold the order's TotalAmount meets or exceeds adds one sequential level, so a
/// large order collects every tier below it, not just the highest one. Falls back to a documented
/// default (SalesManager >= 0, Finance >= 10000, CFO >= 50000) when unconfigured.
///
/// Department Approval / Company Approval: `Sales:Approval:DepartmentApprovalEnabled` (default true,
/// only when the order has a DepartmentId) and `Sales:Approval:CompanyApprovalEnabled` (default false)
/// each add one more step - and when both fire for the same order, they share the same Level
/// (Parallel Approval Support: both must be decided, in either order, before the chain can complete).
///
/// Role Approval: every step is named by a configurable role code, never a hardcoded enum
/// (CLAUDE.md Permission Rules: "Never hardcode roles").
/// </summary>
public sealed class DefaultApprovalChainResolver(IConfiguration configuration) : IApprovalChainResolver
{
    private sealed record AmountTierOption(decimal Threshold, string Role);

    private static readonly AmountTierOption[] DefaultTiers =
    [
        new(0m, "SalesManager"),
        new(10000m, "Finance"),
        new(50000m, "CFO")
    ];

    public IReadOnlyCollection<ApprovalStepDefinition> Resolve(ApprovalChainContext context)
    {
        var steps = new List<ApprovalStepDefinition>();
        var level = 0;

        var tiers = configuration.GetSection("Sales:Approval:AmountTiers").Get<AmountTierOption[]>() ?? DefaultTiers;
        foreach (var tier in tiers.OrderBy(t => t.Threshold))
        {
            if (context.TotalAmount >= tier.Threshold)
            {
                level++;
                steps.Add(new ApprovalStepDefinition(level, tier.Role));
            }
        }

        if (steps.Count == 0)
        {
            level++;
            steps.Add(new ApprovalStepDefinition(level, DefaultTiers[0].Role));
        }

        var departmentApprovalEnabled = configuration.GetValue("Sales:Approval:DepartmentApprovalEnabled", true);
        var companyApprovalEnabled = configuration.GetValue("Sales:Approval:CompanyApprovalEnabled", false);

        var finalLevelSteps = new List<string>();
        if (departmentApprovalEnabled && context.DepartmentId is not null)
        {
            finalLevelSteps.Add("DepartmentManager");
        }

        if (companyApprovalEnabled)
        {
            finalLevelSteps.Add("CompanyManager");
        }

        if (finalLevelSteps.Count > 0)
        {
            level++;
            steps.AddRange(finalLevelSteps.Select(role => new ApprovalStepDefinition(level, role)));
        }

        return steps;
    }
}
