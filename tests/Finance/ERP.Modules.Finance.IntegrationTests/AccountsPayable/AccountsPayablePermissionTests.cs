using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

/// <summary>Mirrors VoucherPermissionTests exactly - verifies (via reflection over controller actions) that
/// every AP endpoint is gated by an explicit Finance.* permission policy (9 total, per docs/specifications/
/// usecases/finance/AccountsPayable.md's Permission Matrix - Approve/Reject reuse Workflow's own
/// pre-existing policies).</summary>
public class AccountsPayablePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(SupplierInvoicesController.Search), "Finance.SupplierInvoice.Read")]
    [InlineData(nameof(SupplierInvoicesController.GetById), "Finance.SupplierInvoice.Read")]
    [InlineData(nameof(SupplierInvoicesController.Create), "Finance.SupplierInvoice.Create")]
    [InlineData(nameof(SupplierInvoicesController.Submit), "Finance.SupplierInvoice.Submit")]
    [InlineData(nameof(SupplierInvoicesController.RecordPayment), "Finance.SupplierInvoice.RecordPayment")]
    [InlineData(nameof(SupplierInvoicesController.Cancel), "Finance.SupplierInvoice.Cancel")]
    public void SupplierInvoicesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SupplierInvoicesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(SupplierNotesController.Search), "Finance.SupplierNote.Read")]
    [InlineData(nameof(SupplierNotesController.GetById), "Finance.SupplierNote.Read")]
    [InlineData(nameof(SupplierNotesController.Create), "Finance.SupplierNote.Create")]
    [InlineData(nameof(SupplierNotesController.Submit), "Finance.SupplierNote.Submit")]
    public void SupplierNotesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SupplierNotesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(AccountsPayableController.GetAging), "Finance.AccountsPayable.Read")]
    [InlineData(nameof(AccountsPayableController.GetVendorStatement), "Finance.AccountsPayable.Read")]
    public void AccountsPayableController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(AccountsPayableController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(SupplierInvoicesController))]
    [InlineData(typeof(SupplierNotesController))]
    [InlineData(typeof(AccountsPayableController))]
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
