using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Cash;

/// <summary>Mirrors VoucherPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Cash endpoint is gated by an explicit Finance.Cash*.* permission policy (docs/specifications/
/// usecases/finance/CashManagement.md's own Permission Matrix).</summary>
public class CashPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CashAccountsController.Search), "Finance.CashAccount.Read")]
    [InlineData(nameof(CashAccountsController.GetById), "Finance.CashAccount.Read")]
    [InlineData(nameof(CashAccountsController.GetBalance), "Finance.CashAccount.Read")]
    [InlineData(nameof(CashAccountsController.Create), "Finance.CashAccount.Create")]
    [InlineData(nameof(CashAccountsController.Update), "Finance.CashAccount.Update")]
    [InlineData(nameof(CashAccountsController.Activate), "Finance.CashAccount.Activate")]
    [InlineData(nameof(CashAccountsController.Deactivate), "Finance.CashAccount.Deactivate")]
    [InlineData(nameof(CashAccountsController.Close), "Finance.CashAccount.Close")]
    public void CashAccountsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CashAccountsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(CashTransactionsController.Search), "Finance.CashTransaction.Read")]
    [InlineData(nameof(CashTransactionsController.Register), "Finance.CashTransaction.Read")]
    [InlineData(nameof(CashTransactionsController.GetById), "Finance.CashTransaction.Read")]
    [InlineData(nameof(CashTransactionsController.CreateReceipt), "Finance.CashTransaction.Create")]
    [InlineData(nameof(CashTransactionsController.CreatePayment), "Finance.CashTransaction.Create")]
    [InlineData(nameof(CashTransactionsController.CreateTransfer), "Finance.CashTransaction.Create")]
    [InlineData(nameof(CashTransactionsController.CreateAdjustment), "Finance.CashTransaction.Create")]
    [InlineData(nameof(CashTransactionsController.Submit), "Finance.CashTransaction.Submit")]
    [InlineData(nameof(CashTransactionsController.Reverse), "Finance.CashTransaction.Reverse")]
    public void CashTransactionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CashTransactionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(CashReconciliationController.GetById), "Finance.CashReconciliation.Read")]
    [InlineData(nameof(CashReconciliationController.Create), "Finance.CashReconciliation.Create")]
    [InlineData(nameof(CashReconciliationController.ToggleLine), "Finance.CashReconciliation.Update")]
    [InlineData(nameof(CashReconciliationController.Complete), "Finance.CashReconciliation.Complete")]
    public void CashReconciliationController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CashReconciliationController), action).Should().Be(expectedPolicy);

    [Fact]
    public void CashClosingController_Close_Requires_ExpectedPolicy() =>
        PolicyOf(typeof(CashClosingController), nameof(CashClosingController.Close)).Should().Be("Finance.CashClosing.Create");

    [Theory]
    [InlineData(typeof(CashAccountsController))]
    [InlineData(typeof(CashTransactionsController))]
    [InlineData(typeof(CashReconciliationController))]
    [InlineData(typeof(CashClosingController))]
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
