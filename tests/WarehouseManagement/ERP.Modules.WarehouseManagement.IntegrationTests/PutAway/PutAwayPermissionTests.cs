using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.PutAway;

/// <summary>Mirrors BinPermissionTests/WarehouseTaskPermissionTests exactly.</summary>
public class PutAwayPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PutAwayTasksController.Search), "WarehouseManagement.PutAway.Read")]
    [InlineData(nameof(PutAwayTasksController.GetById), "WarehouseManagement.PutAway.Read")]
    [InlineData(nameof(PutAwayTasksController.Create), "WarehouseManagement.PutAway.Create")]
    [InlineData(nameof(PutAwayTasksController.ConfirmBin), "WarehouseManagement.PutAway.ConfirmBin")]
    [InlineData(nameof(PutAwayTasksController.ConfirmItem), "WarehouseManagement.PutAway.ConfirmItem")]
    [InlineData(nameof(PutAwayTasksController.ResolveException), "WarehouseManagement.PutAway.ResolveException")]
    [InlineData(nameof(PutAwayTasksController.Complete), "WarehouseManagement.PutAway.Complete")]
    public void PutAwayTasksController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PutAwayTasksController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(PutAwayTasksController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
