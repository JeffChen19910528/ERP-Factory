using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors StockAdjustmentPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Stock Transfer endpoint is gated by an explicit Inventory.StockTransfer.*
/// permission policy.</summary>
public class StockTransferPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(StockTransfersController.Search), "Inventory.StockTransfer.Read")]
    [InlineData(nameof(StockTransfersController.GetById), "Inventory.StockTransfer.Read")]
    [InlineData(nameof(StockTransfersController.Create), "Inventory.StockTransfer.Create")]
    [InlineData(nameof(StockTransfersController.Submit), "Inventory.StockTransfer.Submit")]
    [InlineData(nameof(StockTransfersController.Complete), "Inventory.StockTransfer.Complete")]
    [InlineData(nameof(StockTransfersController.Cancel), "Inventory.StockTransfer.Cancel")]
    public void StockTransfersController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(StockTransfersController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(StockTransfersController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
