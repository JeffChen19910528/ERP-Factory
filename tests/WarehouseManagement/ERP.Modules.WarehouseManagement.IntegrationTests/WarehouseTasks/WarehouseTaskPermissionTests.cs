using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.WarehouseTasks;

/// <summary>Mirrors BinPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Warehouse Task endpoint is gated by an explicit WarehouseManagement.WarehouseTask.* permission
/// policy.</summary>
public class WarehouseTaskPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(WarehouseTasksController.Search), "WarehouseManagement.WarehouseTask.Read")]
    [InlineData(nameof(WarehouseTasksController.GetById), "WarehouseManagement.WarehouseTask.Read")]
    [InlineData(nameof(WarehouseTasksController.GetHistory), "WarehouseManagement.WarehouseTask.Read")]
    [InlineData(nameof(WarehouseTasksController.Create), "WarehouseManagement.WarehouseTask.Create")]
    [InlineData(nameof(WarehouseTasksController.Assign), "WarehouseManagement.WarehouseTask.Assign")]
    [InlineData(nameof(WarehouseTasksController.ChangePriority), "WarehouseManagement.WarehouseTask.ChangePriority")]
    [InlineData(nameof(WarehouseTasksController.Start), "WarehouseManagement.WarehouseTask.Start")]
    [InlineData(nameof(WarehouseTasksController.Complete), "WarehouseManagement.WarehouseTask.Complete")]
    [InlineData(nameof(WarehouseTasksController.Cancel), "WarehouseManagement.WarehouseTask.Cancel")]
    public void WarehouseTasksController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(WarehouseTasksController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(WarehouseTasksController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
