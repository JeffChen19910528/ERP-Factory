using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Picking;

/// <summary>Mirrors PutAwayPermissionTests exactly - reflection-based policy assertions for all 8 Picking
/// permissions (docs/specifications/usecases/warehouse/Picking.md's own Permission Matrix).</summary>
public class PickingPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PickListsController.Search), "WarehouseManagement.Picking.Read")]
    [InlineData(nameof(PickListsController.GetById), "WarehouseManagement.Picking.Read")]
    [InlineData(nameof(PickListsController.Create), "WarehouseManagement.Picking.Create")]
    [InlineData(nameof(PickListsController.ConfirmLine), "WarehouseManagement.Picking.Confirm")]
    [InlineData(nameof(PickListsController.ShortPickLine), "WarehouseManagement.Picking.ShortPick")]
    [InlineData(nameof(PickListsController.ReportException), "WarehouseManagement.Picking.ReportException")]
    [InlineData(nameof(PickListsController.ResolveException), "WarehouseManagement.Picking.ResolveException")]
    [InlineData(nameof(PickListsController.Complete), "WarehouseManagement.Picking.Complete")]
    [InlineData(nameof(PickListsController.Cancel), "WarehouseManagement.Picking.Cancel")]
    public void PickListsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PickListsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(PickListsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
