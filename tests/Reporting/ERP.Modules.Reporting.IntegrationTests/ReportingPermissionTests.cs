using System.Reflection;
using ERP.Modules.Reporting.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Reporting.IntegrationTests;

/// <summary>
/// Verifies (via reflection over controller actions, same approach as RuleEngine's
/// RuleEnginePermissionTests/Sales' ShipmentPermissionTests) that every Reporting endpoint is gated by
/// exactly the permission policy documented in the README: Reporting.Definition.*, Reporting.Execution.*,
/// Reporting.Schedule.*.
/// </summary>
public class ReportingPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(ReportDefinitionsController.Search), "Reporting.Definition.Read")]
    [InlineData(nameof(ReportDefinitionsController.GetById), "Reporting.Definition.Read")]
    [InlineData(nameof(ReportDefinitionsController.Create), "Reporting.Definition.Create")]
    [InlineData(nameof(ReportDefinitionsController.Update), "Reporting.Definition.Update")]
    [InlineData(nameof(ReportDefinitionsController.Activate), "Reporting.Definition.Activate")]
    [InlineData(nameof(ReportDefinitionsController.Deactivate), "Reporting.Definition.Deactivate")]
    [InlineData(nameof(ReportDefinitionsController.Archive), "Reporting.Definition.Archive")]
    public void ReportDefinitionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ReportDefinitionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(ReportExecutionsController.Search), "Reporting.Execution.Read")]
    [InlineData(nameof(ReportExecutionsController.GetStatus), "Reporting.Execution.Read")]
    [InlineData(nameof(ReportExecutionsController.Download), "Reporting.Execution.Read")]
    [InlineData(nameof(ReportExecutionsController.Run), "Reporting.Execution.Run")]
    [InlineData(nameof(ReportExecutionsController.RunAsync), "Reporting.Execution.Run")]
    public void ReportExecutionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ReportExecutionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(ReportSchedulesController.Search), "Reporting.Schedule.Read")]
    [InlineData(nameof(ReportSchedulesController.GetById), "Reporting.Schedule.Read")]
    [InlineData(nameof(ReportSchedulesController.Create), "Reporting.Schedule.Create")]
    [InlineData(nameof(ReportSchedulesController.Update), "Reporting.Schedule.Update")]
    [InlineData(nameof(ReportSchedulesController.Delete), "Reporting.Schedule.Delete")]
    public void ReportSchedulesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ReportSchedulesController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = new[] { typeof(ReportDefinitionsController), typeof(ReportExecutionsController), typeof(ReportSchedulesController) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
