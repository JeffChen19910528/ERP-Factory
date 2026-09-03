using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

/// <summary>Mirrors VoucherPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Budget endpoint is gated by an explicit Finance.Budget.* permission policy (5 total, per
/// docs/specifications/usecases/finance/BudgetManagement.md - Approve/Reject are gated by Workflow's own
/// pre-existing policies, never a Finance-specific one).</summary>
public class BudgetPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(BudgetDefinitionsController.Search), "Finance.Budget.Read")]
    [InlineData(nameof(BudgetDefinitionsController.GetById), "Finance.Budget.Read")]
    [InlineData(nameof(BudgetDefinitionsController.Create), "Finance.Budget.Create")]
    [InlineData(nameof(BudgetDefinitionsController.AddLine), "Finance.Budget.Create")]
    [InlineData(nameof(BudgetDefinitionsController.AllocateLines), "Finance.Budget.Create")]
    [InlineData(nameof(BudgetDefinitionsController.Submit), "Finance.Budget.Submit")]
    [InlineData(nameof(BudgetDefinitionsController.Freeze), "Finance.Budget.Freeze")]
    [InlineData(nameof(BudgetDefinitionsController.Revise), "Finance.Budget.Revise")]
    [InlineData(nameof(BudgetDefinitionsController.BudgetVsActual), "Finance.Budget.Read")]
    [InlineData(nameof(BudgetDefinitionsController.Utilization), "Finance.Budget.Read")]
    [InlineData(nameof(BudgetDefinitionsController.Variance), "Finance.Budget.Read")]
    public void BudgetDefinitionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BudgetDefinitionsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(BudgetDefinitionsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }

    /// <summary>Budget deliberately ships no Finance-side Approve/Reject permission - the Workflow module's
    /// own generic policies are the only approval path (Business Rule 6).</summary>
    [Fact]
    public void BudgetDefinitionsController_Should_Expose_No_FinanceSide_ApproveOrRejectPolicy()
    {
        var policies = typeof(BudgetDefinitionsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy)
            .ToList();

        policies.Should().NotContain("Finance.Budget.Approve");
        policies.Should().NotContain("Finance.Budget.Reject");
    }
}
