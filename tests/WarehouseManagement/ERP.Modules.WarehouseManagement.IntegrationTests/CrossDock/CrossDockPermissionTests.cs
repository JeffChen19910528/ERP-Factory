using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.CrossDock;

/// <summary>Mirrors PutAwayPermissionTests/WavePermissionTests exactly.</summary>
public class CrossDockPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CrossDockTasksController.Search), "WarehouseManagement.CrossDock.Read")]
    [InlineData(nameof(CrossDockTasksController.GetById), "WarehouseManagement.CrossDock.Read")]
    [InlineData(nameof(CrossDockTasksController.GetHistory), "WarehouseManagement.CrossDock.Read")]
    [InlineData(nameof(CrossDockTasksController.Create), "WarehouseManagement.CrossDock.Create")]
    [InlineData(nameof(CrossDockTasksController.ConfirmSourceBin), "WarehouseManagement.CrossDock.ConfirmSourceBin")]
    [InlineData(nameof(CrossDockTasksController.ConfirmItem), "WarehouseManagement.CrossDock.ConfirmItem")]
    [InlineData(nameof(CrossDockTasksController.ConfirmDestinationBin), "WarehouseManagement.CrossDock.ConfirmDestinationBin")]
    [InlineData(nameof(CrossDockTasksController.ResolveException), "WarehouseManagement.CrossDock.ResolveException")]
    [InlineData(nameof(CrossDockTasksController.Complete), "WarehouseManagement.CrossDock.Complete")]
    [InlineData(nameof(CrossDockTasksController.Cancel), "WarehouseManagement.CrossDock.Cancel")]
    public void CrossDockTasksController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CrossDockTasksController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(CrossDockTasksController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
