using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call) that every CommissionPlan
/// endpoint is gated by exactly the permission policy this feature specifies - mirrors
/// PromotionPermissionTests' own style.
/// </summary>
public class CommissionPlanPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CommissionPlansController.Search), "Sales.CommissionPlan.Read")]
    [InlineData(nameof(CommissionPlansController.GetById), "Sales.CommissionPlan.Read")]
    [InlineData(nameof(CommissionPlansController.Create), "Sales.CommissionPlan.Create")]
    [InlineData(nameof(CommissionPlansController.Update), "Sales.CommissionPlan.Update")]
    [InlineData(nameof(CommissionPlansController.Activate), "Sales.CommissionPlan.Activate")]
    [InlineData(nameof(CommissionPlansController.Deactivate), "Sales.CommissionPlan.Deactivate")]
    [InlineData(nameof(CommissionPlansController.Expire), "Sales.CommissionPlan.Deactivate")]
    [InlineData(nameof(CommissionPlansController.Archive), "Sales.CommissionPlan.Archive")]
    [InlineData(nameof(CommissionPlansController.CreateNewVersion), "Sales.CommissionPlan.Create")]
    public void CommissionPlansController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CommissionPlansController), action).Should().Be(expectedPolicy);
}
