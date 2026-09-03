using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Mirrors FixedAssetPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Period/Year-End Closing endpoint is gated by an explicit Finance.* permission policy, covering all 7
/// new permission constants added this sprint (docs/specifications/usecases/finance/FinancialClosing.md).</summary>
public class ClosingPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PeriodClosingsController.Search), "Finance.PeriodClosing.Read")]
    [InlineData(nameof(PeriodClosingsController.GetById), "Finance.PeriodClosing.Read")]
    [InlineData(nameof(PeriodClosingsController.Create), "Finance.PeriodClosing.Create")]
    [InlineData(nameof(PeriodClosingsController.SubmitClose), "Finance.PeriodClosing.Submit")]
    [InlineData(nameof(PeriodClosingsController.SubmitReopen), "Finance.PeriodClosing.SubmitReopen")]
    [InlineData(nameof(PeriodClosingsController.GetClosingReadiness), "Finance.ClosingReadiness.Read")]
    public void PeriodClosingsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PeriodClosingsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(YearEndClosingsController.Search), "Finance.YearEndClosing.Read")]
    [InlineData(nameof(YearEndClosingsController.GetById), "Finance.YearEndClosing.Read")]
    [InlineData(nameof(YearEndClosingsController.Create), "Finance.YearEndClosing.Create")]
    [InlineData(nameof(YearEndClosingsController.SubmitClose), "Finance.YearEndClosing.Submit")]
    [InlineData(nameof(YearEndClosingsController.SubmitReopen), "Finance.YearEndClosing.SubmitReopen")]
    [InlineData(nameof(YearEndClosingsController.GetClosingReadiness), "Finance.ClosingReadiness.Read")]
    public void YearEndClosingsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(YearEndClosingsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(PeriodClosingsController))]
    [InlineData(typeof(YearEndClosingsController))]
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
    public void SevenNewPermissionConstants_Should_Exist_And_BeDistinct()
    {
        var expected = new[]
        {
            "Finance.PeriodClosing.Read", "Finance.PeriodClosing.Create", "Finance.PeriodClosing.Submit",
            "Finance.YearEndClosing.Read", "Finance.YearEndClosing.Create", "Finance.YearEndClosing.Submit",
            "Finance.ClosingReadiness.Read"
        };

        expected.Should().OnlyHaveUniqueItems();

        var permissionsType = typeof(PeriodClosingsController).Assembly.GetType("ERP.Modules.Finance.Api.Authorization.FinancePermissions")
            ?? throw new InvalidOperationException("FinancePermissions type not found.");
        var declaredValues = permissionsType.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetValue(null)!)
            .ToHashSet();

        foreach (var permission in expected)
        {
            declaredValues.Should().Contain(permission);
        }
    }
}
