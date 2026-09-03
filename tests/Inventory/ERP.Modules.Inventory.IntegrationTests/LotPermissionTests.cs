using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors StockTransferPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Lot endpoint is gated by an explicit Inventory.Lot.* permission policy.</summary>
public class LotPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(LotsController.Search), "Inventory.Lot.Read")]
    [InlineData(nameof(LotsController.GetById), "Inventory.Lot.Read")]
    [InlineData(nameof(LotsController.GetAvailability), "Inventory.Lot.Read")]
    [InlineData(nameof(LotsController.GetHistory), "Inventory.Lot.Read")]
    [InlineData(nameof(LotsController.GetReservations), "Inventory.Lot.Read")]
    [InlineData(nameof(LotsController.Create), "Inventory.Lot.Create")]
    [InlineData(nameof(LotsController.UpdateDetails), "Inventory.Lot.Update")]
    [InlineData(nameof(LotsController.Quarantine), "Inventory.Lot.ManageStatus")]
    [InlineData(nameof(LotsController.Release), "Inventory.Lot.ManageStatus")]
    [InlineData(nameof(LotsController.Recall), "Inventory.Lot.ManageStatus")]
    [InlineData(nameof(LotsController.Expire), "Inventory.Lot.ManageStatus")]
    [InlineData(nameof(LotsController.Close), "Inventory.Lot.ManageStatus")]
    public void LotsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(LotsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(LotsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
