using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Bins;

/// <summary>Mirrors StockTransferPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Bin endpoint is gated by an explicit WarehouseManagement.Bin.* permission
/// policy.</summary>
public class BinPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(BinsController.Search), "WarehouseManagement.Bin.Read")]
    [InlineData(nameof(BinsController.GetById), "WarehouseManagement.Bin.Read")]
    [InlineData(nameof(BinsController.GetAvailability), "WarehouseManagement.Bin.Read")]
    [InlineData(nameof(BinsController.Create), "WarehouseManagement.Bin.Create")]
    [InlineData(nameof(BinsController.Update), "WarehouseManagement.Bin.Update")]
    [InlineData(nameof(BinsController.Activate), "WarehouseManagement.Bin.ChangeStatus")]
    [InlineData(nameof(BinsController.Block), "WarehouseManagement.Bin.ChangeStatus")]
    [InlineData(nameof(BinsController.SetUnderMaintenance), "WarehouseManagement.Bin.ChangeStatus")]
    [InlineData(nameof(BinsController.MarkFull), "WarehouseManagement.Bin.ChangeStatus")]
    [InlineData(nameof(BinsController.Deactivate), "WarehouseManagement.Bin.ChangeStatus")]
    [InlineData(nameof(BinsController.Delete), "WarehouseManagement.Bin.Delete")]
    public void BinsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BinsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(BinsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
