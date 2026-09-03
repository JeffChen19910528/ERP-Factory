using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors CycleCountPlanPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Stock Adjustment endpoint is gated by an explicit Inventory.StockAdjustment.*
/// permission policy.</summary>
public class StockAdjustmentPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(StockAdjustmentsController.Search), "Inventory.StockAdjustment.Read")]
    [InlineData(nameof(StockAdjustmentsController.GetById), "Inventory.StockAdjustment.Read")]
    [InlineData(nameof(StockAdjustmentsController.Create), "Inventory.StockAdjustment.Create")]
    [InlineData(nameof(StockAdjustmentsController.Submit), "Inventory.StockAdjustment.Submit")]
    [InlineData(nameof(StockAdjustmentsController.Complete), "Inventory.StockAdjustment.Complete")]
    [InlineData(nameof(StockAdjustmentsController.Cancel), "Inventory.StockAdjustment.Cancel")]
    public void StockAdjustmentsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(StockAdjustmentsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(StockAdjustmentsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
