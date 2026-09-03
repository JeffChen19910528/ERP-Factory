using System.Reflection;
using ERP.Modules.Dashboard.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Dashboard.IntegrationTests;

/// <summary>
/// Verifies (via reflection over controller actions, same approach as Reporting's
/// ReportingPermissionTests/RuleEngine's RuleEnginePermissionTests) that every Dashboard endpoint is gated
/// by exactly the permission policy documented in the README: Dashboard.Definition.*, Dashboard.Widget.Manage.
/// </summary>
public class DashboardPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(DashboardDefinitionsController.Search), "Dashboard.Definition.Read")]
    [InlineData(nameof(DashboardDefinitionsController.GetById), "Dashboard.Definition.Read")]
    [InlineData(nameof(DashboardDefinitionsController.Create), "Dashboard.Definition.Create")]
    [InlineData(nameof(DashboardDefinitionsController.Update), "Dashboard.Definition.Update")]
    [InlineData(nameof(DashboardDefinitionsController.Activate), "Dashboard.Definition.Activate")]
    [InlineData(nameof(DashboardDefinitionsController.Deactivate), "Dashboard.Definition.Deactivate")]
    [InlineData(nameof(DashboardDefinitionsController.Archive), "Dashboard.Definition.Archive")]
    [InlineData(nameof(DashboardDefinitionsController.AddWidget), "Dashboard.Widget.Manage")]
    [InlineData(nameof(DashboardDefinitionsController.UpdateWidget), "Dashboard.Widget.Manage")]
    [InlineData(nameof(DashboardDefinitionsController.RemoveWidget), "Dashboard.Widget.Manage")]
    [InlineData(nameof(DashboardDefinitionsController.RepositionWidget), "Dashboard.Widget.Manage")]
    public void DashboardDefinitionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(DashboardDefinitionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(DashboardDataController.GetData), "Dashboard.Definition.Read")]
    [InlineData(nameof(DashboardDataController.GetWidgetDrillDownTarget), "Dashboard.Definition.Read")]
    public void DashboardDataController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(DashboardDataController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = new[] { typeof(DashboardDefinitionsController), typeof(DashboardDataController) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
