using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>Mirrors FixedAssetPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Depreciation Schedule/Run/Reference endpoint is gated by an explicit Finance.Depreciation* permission
/// policy (10 total).</summary>
public class DepreciationPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(DepreciationSchedulesController.Search), "Finance.DepreciationSchedule.Read")]
    [InlineData(nameof(DepreciationSchedulesController.GetById), "Finance.DepreciationSchedule.Read")]
    [InlineData(nameof(DepreciationSchedulesController.Create), "Finance.DepreciationSchedule.Create")]
    [InlineData(nameof(DepreciationSchedulesController.Suspend), "Finance.DepreciationSchedule.Suspend")]
    [InlineData(nameof(DepreciationSchedulesController.CreateAdjustment), "Finance.DepreciationSchedule.Adjust")]
    [InlineData(nameof(DepreciationSchedulesController.ReversePeriod), "Finance.DepreciationRun.Reverse")]
    public void DepreciationSchedulesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(DepreciationSchedulesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(DepreciationRunsController.Preview), "Finance.DepreciationRun.Preview")]
    [InlineData(nameof(DepreciationRunsController.Create), "Finance.DepreciationRun.Create")]
    [InlineData(nameof(DepreciationRunsController.Search), "Finance.DepreciationRun.Read")]
    [InlineData(nameof(DepreciationRunsController.GetById), "Finance.DepreciationRun.Read")]
    [InlineData(nameof(DepreciationRunsController.Submit), "Finance.DepreciationRun.Submit")]
    public void DepreciationRunsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(DepreciationRunsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(DepreciationReferenceController.GetMethods), "Finance.DepreciationMethod.Read")]
    [InlineData(nameof(DepreciationReferenceController.GetHistory), "Finance.DepreciationSchedule.Read")]
    public void DepreciationReferenceController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(DepreciationReferenceController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(DepreciationSchedulesController))]
    [InlineData(typeof(DepreciationRunsController))]
    [InlineData(typeof(DepreciationReferenceController))]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy(Type controllerType)
    {
        var controllerActionMethods = controllerType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }

    [Fact]
    public void FinancePermissions_Should_Declare_AllTenDepreciationConstants()
    {
        var constants = typeof(ERP.Modules.Finance.Api.Authorization.FinancePermissions)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.Name.Contains("Depreciation"))
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        constants.Should().HaveCount(10);
        constants.Should().OnlyHaveUniqueItems();
        constants.Should().OnlyContain(c => c.StartsWith("Finance.Depreciation"));
    }
}
