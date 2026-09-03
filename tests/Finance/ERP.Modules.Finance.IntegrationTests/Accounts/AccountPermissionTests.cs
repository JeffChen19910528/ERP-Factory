using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Accounts;

/// <summary>Mirrors BinPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Account endpoint is gated by an explicit Finance.Account.* permission policy.</summary>
public class AccountPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(AccountsController.Search), "Finance.Account.Read")]
    [InlineData(nameof(AccountsController.GetTree), "Finance.Account.Read")]
    [InlineData(nameof(AccountsController.GetById), "Finance.Account.Read")]
    [InlineData(nameof(AccountsController.Create), "Finance.Account.Create")]
    [InlineData(nameof(AccountsController.Update), "Finance.Account.Update")]
    [InlineData(nameof(AccountsController.Reparent), "Finance.Account.Reparent")]
    [InlineData(nameof(AccountsController.Activate), "Finance.Account.Activate")]
    [InlineData(nameof(AccountsController.Deactivate), "Finance.Account.Deactivate")]
    [InlineData(nameof(AccountsController.Close), "Finance.Account.Close")]
    public void AccountsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(AccountsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(AccountsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
