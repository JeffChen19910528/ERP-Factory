using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors BatchPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Costing endpoint is gated by an explicit Inventory.Costing.* permission policy.</summary>
public class CostingPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CostingController.GetPolicyById), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.GetPolicyByProductWarehouse), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.CreatePolicy), "Inventory.Costing.Create")]
    [InlineData(nameof(CostingController.ChangeMethod), "Inventory.Costing.Update")]
    [InlineData(nameof(CostingController.UpdateStandardCost), "Inventory.Costing.Update")]
    [InlineData(nameof(CostingController.Recalculate), "Inventory.Costing.Recalculate")]
    [InlineData(nameof(CostingController.GetValuation), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.GetLayers), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.GetValueHistory), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.SearchAdjustments), "Inventory.Costing.Read")]
    [InlineData(nameof(CostingController.CreateAdjustment), "Inventory.Costing.Adjust")]
    public void CostingController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CostingController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(CostingController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
