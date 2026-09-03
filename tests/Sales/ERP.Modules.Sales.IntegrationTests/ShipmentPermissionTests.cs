using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call - no in-memory host
/// exists for the Sales module's tests) that every Shipment endpoint is gated by exactly the
/// permission policy this feature specifies: Sales.Shipment.Create/Update/Cancel/Confirm/Deliver, plus
/// the inferred Read policy for query endpoints. A regression here means an action either lost its
/// `[Authorize(Policy = ...)]` attribute entirely or drifted from the documented permission code.
/// </summary>
public class ShipmentPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(ShipmentsController.Search), "Sales.Shipment.Read")]
    [InlineData(nameof(ShipmentsController.GetById), "Sales.Shipment.Read")]
    [InlineData(nameof(ShipmentsController.GetStatus), "Sales.Shipment.Read")]
    [InlineData(nameof(ShipmentsController.GetHistory), "Sales.Shipment.Read")]
    [InlineData(nameof(ShipmentsController.GetDashboard), "Sales.Shipment.Read")]
    [InlineData(nameof(ShipmentsController.Create), "Sales.Shipment.Create")]
    [InlineData(nameof(ShipmentsController.GeneratePickList), "Sales.Shipment.Update")]
    [InlineData(nameof(ShipmentsController.ConfirmPicking), "Sales.Shipment.Confirm")]
    [InlineData(nameof(ShipmentsController.ConfirmPacking), "Sales.Shipment.Confirm")]
    [InlineData(nameof(ShipmentsController.Ship), "Sales.Shipment.Confirm")]
    [InlineData(nameof(ShipmentsController.ConfirmDelivery), "Sales.Shipment.Deliver")]
    [InlineData(nameof(ShipmentsController.Cancel), "Sales.Shipment.Cancel")]
    public void ShipmentsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ShipmentsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void DeliverPolicy_Should_GateOnly_ConfirmDelivery()
    {
        var deliverGatedActions = typeof(ShipmentsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "Sales.Shipment.Deliver")
            .ToList();

        deliverGatedActions.Should().ContainSingle(m => m.Name == nameof(ShipmentsController.ConfirmDelivery));
    }

    [Fact]
    public void CancelPolicy_Should_GateOnly_Cancel()
    {
        var cancelGatedActions = typeof(ShipmentsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "Sales.Shipment.Cancel")
            .ToList();

        cancelGatedActions.Should().ContainSingle(m => m.Name == nameof(ShipmentsController.Cancel));
    }
}
