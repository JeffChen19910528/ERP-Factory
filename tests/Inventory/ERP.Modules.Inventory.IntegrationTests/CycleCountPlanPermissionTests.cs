using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors PurchaseReturnPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Cycle Count Plan endpoint is gated by an explicit Inventory.CycleCount.* permission
/// policy.</summary>
public class CycleCountPlanPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CycleCountPlansController.Search), "Inventory.CycleCount.Read")]
    [InlineData(nameof(CycleCountPlansController.GetById), "Inventory.CycleCount.Read")]
    [InlineData(nameof(CycleCountPlansController.GetCountSheet), "Inventory.CycleCount.Read")]
    [InlineData(nameof(CycleCountPlansController.Create), "Inventory.CycleCount.Create")]
    [InlineData(nameof(CycleCountPlansController.RecordPhysicalCount), "Inventory.CycleCount.Create")]
    [InlineData(nameof(CycleCountPlansController.RequestRecount), "Inventory.CycleCount.Create")]
    [InlineData(nameof(CycleCountPlansController.Submit), "Inventory.CycleCount.Submit")]
    [InlineData(nameof(CycleCountPlansController.Complete), "Inventory.CycleCount.Complete")]
    [InlineData(nameof(CycleCountPlansController.Cancel), "Inventory.CycleCount.Cancel")]
    public void CycleCountPlansController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CycleCountPlansController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(CycleCountPlansController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
