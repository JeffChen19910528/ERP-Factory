using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.AccountsReceivable;

/// <summary>Mirrors AccountsPayablePermissionTests exactly - verifies (via reflection over controller
/// actions) that every AR endpoint is gated by an explicit Finance.* permission policy (9 total, per docs/
/// specifications/usecases/finance/AccountsReceivable.md's Permission Matrix - Approve/Reject reuse
/// Workflow's own pre-existing policies).</summary>
public class AccountsReceivablePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CustomerInvoicesController.Search), "Finance.CustomerInvoice.Read")]
    [InlineData(nameof(CustomerInvoicesController.GetById), "Finance.CustomerInvoice.Read")]
    [InlineData(nameof(CustomerInvoicesController.Create), "Finance.CustomerInvoice.Create")]
    [InlineData(nameof(CustomerInvoicesController.Submit), "Finance.CustomerInvoice.Submit")]
    [InlineData(nameof(CustomerInvoicesController.RecordCollection), "Finance.CustomerInvoice.RecordCollection")]
    [InlineData(nameof(CustomerInvoicesController.Cancel), "Finance.CustomerInvoice.Cancel")]
    public void CustomerInvoicesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CustomerInvoicesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(CustomerNotesController.Search), "Finance.CustomerNote.Read")]
    [InlineData(nameof(CustomerNotesController.GetById), "Finance.CustomerNote.Read")]
    [InlineData(nameof(CustomerNotesController.Create), "Finance.CustomerNote.Create")]
    [InlineData(nameof(CustomerNotesController.Submit), "Finance.CustomerNote.Submit")]
    public void CustomerNotesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CustomerNotesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(AccountsReceivableController.GetAging), "Finance.AccountsReceivable.Read")]
    [InlineData(nameof(AccountsReceivableController.GetCustomerStatement), "Finance.AccountsReceivable.Read")]
    public void AccountsReceivableController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(AccountsReceivableController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(CustomerInvoicesController))]
    [InlineData(typeof(CustomerNotesController))]
    [InlineData(typeof(AccountsReceivableController))]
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
}
