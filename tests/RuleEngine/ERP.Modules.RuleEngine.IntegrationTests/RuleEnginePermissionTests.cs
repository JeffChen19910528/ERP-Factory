using System.Reflection;
using ERP.Modules.RuleEngine.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.RuleEngine.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call - same approach as
/// Sales' ShipmentPermissionTests/SalesReturnPermissionTests and Inventory's ReservationPermissionTests)
/// that every RuleEngine endpoint is gated by exactly the permission policy this feature specifies:
/// RuleEngine.Read/Create/Update/Activate/Deactivate/Archive/Evaluate. A regression here means an
/// action either lost its [Authorize(Policy = ...)] attribute entirely or drifted from the documented
/// permission code.
/// </summary>
public class RuleEnginePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(RuleDefinitionsController.Search), "RuleEngine.Read")]
    [InlineData(nameof(RuleDefinitionsController.GetById), "RuleEngine.Read")]
    [InlineData(nameof(RuleDefinitionsController.Create), "RuleEngine.Create")]
    [InlineData(nameof(RuleDefinitionsController.Update), "RuleEngine.Update")]
    [InlineData(nameof(RuleDefinitionsController.Activate), "RuleEngine.Activate")]
    [InlineData(nameof(RuleDefinitionsController.Deactivate), "RuleEngine.Deactivate")]
    [InlineData(nameof(RuleDefinitionsController.Archive), "RuleEngine.Archive")]
    [InlineData(nameof(RuleDefinitionsController.CreateNewVersion), "RuleEngine.Create")]
    public void RuleDefinitionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RuleDefinitionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(RuleEvaluationController.Evaluate), "RuleEngine.Evaluate")]
    public void RuleEvaluationController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RuleEvaluationController), action).Should().Be(expectedPolicy);

    [Fact]
    public void ArchivePolicy_Should_GateOnly_Archive()
    {
        var archiveGatedActions = typeof(RuleDefinitionsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "RuleEngine.Archive")
            .ToList();

        archiveGatedActions.Should().ContainSingle(m => m.Name == nameof(RuleDefinitionsController.Archive));
    }

    [Fact]
    public void EvaluatePolicy_Should_GateOnly_RuleEvaluationController()
    {
        var evaluateGatedActions = typeof(RuleDefinitionsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == "RuleEngine.Evaluate")
            .ToList();

        evaluateGatedActions.Should().BeEmpty();
    }

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = new[] { typeof(RuleDefinitionsController), typeof(RuleEvaluationController) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
