using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

/// <summary>Mirrors CashPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Bank endpoint is gated by an explicit Finance.Bank*.* permission policy (docs/specifications/
/// usecases/finance/BankManagement.md's own Permission Matrix).</summary>
public class BankPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(BankAccountsController.Search), "Finance.BankAccount.Read")]
    [InlineData(nameof(BankAccountsController.GetById), "Finance.BankAccount.Read")]
    [InlineData(nameof(BankAccountsController.GetBalance), "Finance.BankAccount.Read")]
    [InlineData(nameof(BankAccountsController.Create), "Finance.BankAccount.Create")]
    [InlineData(nameof(BankAccountsController.Update), "Finance.BankAccount.Update")]
    [InlineData(nameof(BankAccountsController.Activate), "Finance.BankAccount.Activate")]
    [InlineData(nameof(BankAccountsController.Deactivate), "Finance.BankAccount.Deactivate")]
    [InlineData(nameof(BankAccountsController.Close), "Finance.BankAccount.Close")]
    public void BankAccountsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BankAccountsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(BankTransactionsController.Search), "Finance.BankTransaction.Read")]
    [InlineData(nameof(BankTransactionsController.Register), "Finance.BankTransaction.Read")]
    [InlineData(nameof(BankTransactionsController.GetById), "Finance.BankTransaction.Read")]
    [InlineData(nameof(BankTransactionsController.CreateDeposit), "Finance.BankTransaction.Create")]
    [InlineData(nameof(BankTransactionsController.CreateWithdrawal), "Finance.BankTransaction.Create")]
    [InlineData(nameof(BankTransactionsController.CreateTransfer), "Finance.BankTransaction.Create")]
    [InlineData(nameof(BankTransactionsController.CreateFee), "Finance.BankTransaction.Create")]
    [InlineData(nameof(BankTransactionsController.CreateInterest), "Finance.BankTransaction.Create")]
    [InlineData(nameof(BankTransactionsController.Submit), "Finance.BankTransaction.Submit")]
    [InlineData(nameof(BankTransactionsController.Reverse), "Finance.BankTransaction.Reverse")]
    public void BankTransactionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BankTransactionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(BankStatementsController.Search), "Finance.BankStatement.Read")]
    [InlineData(nameof(BankStatementsController.GetById), "Finance.BankStatement.Read")]
    [InlineData(nameof(BankStatementsController.Import), "Finance.BankStatement.Import")]
    public void BankStatementsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BankStatementsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(BankReconciliationController.GetById), "Finance.BankReconciliation.Read")]
    [InlineData(nameof(BankReconciliationController.Create), "Finance.BankReconciliation.Create")]
    [InlineData(nameof(BankReconciliationController.MatchLine), "Finance.BankReconciliation.Match")]
    [InlineData(nameof(BankReconciliationController.AdjustLine), "Finance.BankReconciliation.Adjust")]
    [InlineData(nameof(BankReconciliationController.Complete), "Finance.BankReconciliation.Complete")]
    public void BankReconciliationController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BankReconciliationController), action).Should().Be(expectedPolicy);

    [Fact]
    public void BankClosingController_Close_Requires_ExpectedPolicy() =>
        PolicyOf(typeof(BankClosingController), nameof(BankClosingController.Close)).Should().Be("Finance.BankClosing.Create");

    [Theory]
    [InlineData(typeof(BankAccountsController))]
    [InlineData(typeof(BankTransactionsController))]
    [InlineData(typeof(BankStatementsController))]
    [InlineData(typeof(BankReconciliationController))]
    [InlineData(typeof(BankClosingController))]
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
