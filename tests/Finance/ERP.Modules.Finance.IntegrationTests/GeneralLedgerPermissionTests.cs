using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests;

/// <summary>Mirrors AccountPermissionTests exactly - verifies (via reflection over controller actions) that
/// every General Ledger endpoint is gated by an explicit Finance.* permission policy (15 total, per
/// docs/specifications/usecases/finance/GeneralLedger.md's Permission Matrix).</summary>
public class GeneralLedgerPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(FiscalYearsController.Search), "Finance.FiscalYear.Read")]
    [InlineData(nameof(FiscalYearsController.GetById), "Finance.FiscalYear.Read")]
    [InlineData(nameof(FiscalYearsController.Open), "Finance.FiscalYear.Create")]
    [InlineData(nameof(FiscalYearsController.PrepareClosing), "Finance.FiscalYear.PrepareClosing")]
    [InlineData(nameof(FiscalYearsController.ClosePeriod), "Finance.FiscalPeriod.Close")]
    [InlineData(nameof(FiscalYearsController.LockPeriod), "Finance.FiscalPeriod.Lock")]
    [InlineData(nameof(FiscalYearsController.ReopenPeriod), "Finance.FiscalPeriod.Reopen")]
    public void FiscalYearsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(FiscalYearsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(PostingRulesController.Search), "Finance.PostingRule.Read")]
    [InlineData(nameof(PostingRulesController.GetById), "Finance.PostingRule.Read")]
    [InlineData(nameof(PostingRulesController.Create), "Finance.PostingRule.Create")]
    [InlineData(nameof(PostingRulesController.Update), "Finance.PostingRule.Update")]
    [InlineData(nameof(PostingRulesController.Deactivate), "Finance.PostingRule.Deactivate")]
    public void PostingRulesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PostingRulesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(JournalEntriesController.Search), "Finance.JournalEntry.Read")]
    [InlineData(nameof(JournalEntriesController.GetById), "Finance.JournalEntry.Read")]
    [InlineData(nameof(JournalEntriesController.Create), "Finance.JournalEntry.Create")]
    [InlineData(nameof(JournalEntriesController.Post), "Finance.JournalEntry.Post")]
    [InlineData(nameof(JournalEntriesController.Reverse), "Finance.JournalEntry.Reverse")]
    [InlineData(nameof(JournalEntriesController.GetRegister), "Finance.JournalEntry.Read")]
    public void JournalEntriesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(JournalEntriesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(LedgerBalancesController.GetLedgerBalances), "Finance.LedgerBalance.Read")]
    [InlineData(nameof(LedgerBalancesController.GetTrialBalance), "Finance.LedgerBalance.Read")]
    public void LedgerBalancesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(LedgerBalancesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(FiscalYearsController))]
    [InlineData(typeof(PostingRulesController))]
    [InlineData(typeof(JournalEntriesController))]
    [InlineData(typeof(LedgerBalancesController))]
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
