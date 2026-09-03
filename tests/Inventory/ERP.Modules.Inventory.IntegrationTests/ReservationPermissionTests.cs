using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call - no in-memory host
/// exists for the Inventory module's tests) that every Reservation/Stock endpoint is gated by exactly
/// the permission policy this feature specifies: Sales.Inventory.Reserve/Release/Override, plus the
/// inferred Read policy for query endpoints. A regression here means an action either lost its
/// `[Authorize(Policy = ...)]` attribute entirely or drifted from the documented permission code.
/// </summary>
public class ReservationPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(ReservationsController.Search), "Sales.Inventory.Read")]
    [InlineData(nameof(ReservationsController.GetById), "Sales.Inventory.Read")]
    [InlineData(nameof(ReservationsController.GetStatus), "Sales.Inventory.Read")]
    [InlineData(nameof(ReservationsController.GetStatusBySource), "Sales.Inventory.Read")]
    [InlineData(nameof(ReservationsController.GetHistory), "Sales.Inventory.Read")]
    [InlineData(nameof(ReservationsController.Reserve), "Sales.Inventory.Reserve")]
    [InlineData(nameof(ReservationsController.Release), "Sales.Inventory.Release")]
    [InlineData(nameof(ReservationsController.Cancel), "Sales.Inventory.Release")]
    [InlineData(nameof(ReservationsController.Rollback), "Sales.Inventory.Override")]
    public void ReservationsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ReservationsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(StockController.GetProductStock), "Sales.Inventory.Read")]
    [InlineData(nameof(StockController.Receive), "Sales.Inventory.Override")]
    [InlineData(nameof(StockController.GetDashboard), "Sales.Inventory.Read")]
    public void StockController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(StockController), action).Should().Be(expectedPolicy);

    [Fact]
    public void RollbackAction_Should_Be_TheOnly_ReservationsAction_RequiringOverridePolicy()
    {
        var overrideGatedActions = typeof(ReservationsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "Sales.Inventory.Override")
            .ToList();

        overrideGatedActions.Should().ContainSingle(m => m.Name == nameof(ReservationsController.Rollback));
    }
}
