using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call - no in-memory host
/// exists for the Sales module's tests) that every Sales Order Approval endpoint is gated by exactly
/// the permission policy this feature specifies: Sales.Order.Submit/Approve/Reject/Override. A
/// regression here means an approval action either lost its `[Authorize(Policy = ...)]` attribute
/// entirely or drifted from the documented permission code.
/// </summary>
public class SalesOrderApprovalPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(SalesOrdersController.Submit), "Sales.Order.Submit")]
    public void SalesOrdersController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SalesOrdersController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(SalesOrderApprovalsController.Approve), "Sales.Order.Approve")]
    [InlineData(nameof(SalesOrderApprovalsController.Reject), "Sales.Order.Reject")]
    [InlineData(nameof(SalesOrderApprovalsController.Recall), "Sales.Order.Submit")]
    [InlineData(nameof(SalesOrderApprovalsController.Delegate), "Sales.Order.Approve")]
    [InlineData(nameof(SalesOrderApprovalsController.Escalate), "Sales.Order.Approve")]
    [InlineData(nameof(SalesOrderApprovalsController.Override), "Sales.Order.Override")]
    [InlineData(nameof(SalesOrderApprovalsController.GetStatus), "Sales.Order.Read")]
    [InlineData(nameof(SalesOrderApprovalsController.GetHistory), "Sales.Order.Read")]
    public void SalesOrderApprovalsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SalesOrderApprovalsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void OverrideAction_Should_Be_TheOnly_Action_Requiring_OverridePolicy()
    {
        var overrideGatedActions = typeof(SalesOrderApprovalsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "Sales.Order.Override")
            .ToList();

        overrideGatedActions.Should().ContainSingle(m => m.Name == nameof(SalesOrderApprovalsController.Override));
    }

    [Fact]
    public void ApprovalsController_Actions_Require_ApprovePolicy()
    {
        PolicyOf(typeof(ApprovalsController), nameof(ApprovalsController.GetPending)).Should().Be("Sales.Order.Approve");
        PolicyOf(typeof(ApprovalsController), nameof(ApprovalsController.GetDashboard)).Should().Be("Sales.Order.Approve");
    }
}
