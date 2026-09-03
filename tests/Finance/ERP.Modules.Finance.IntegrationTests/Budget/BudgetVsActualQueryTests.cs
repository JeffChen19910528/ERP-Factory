using ERP.Modules.Finance.Application.Budget.Commands.AllocateLines;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetUtilization;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVariance;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVsActual;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.Budget;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

/// <summary>
/// Budget vs Actual / Utilization / Variance over real LedgerBalance fixture data. Every Actual figure here
/// comes from the LedgerBalance projection alone - never from raw Journal Entries and never from a second
/// aggregate (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules 8-10).
/// </summary>
public class BudgetVsActualQueryTests : BudgetIntegrationTestBase
{
    private static readonly Guid DepartmentId = Guid.NewGuid();

    private async Task<(Guid DefinitionId, BudgetFixture Fixture)> ArrangeAsync(ISender sender)
    {
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Operating Budget", fixture.FiscalYearId, BudgetScenario.Baseline, null));

        await sender.Send(new AllocateLinesCommand(definitionId, [
            new BudgetLineRequest(
                fixture.ExpenseAccountId, fixture.FirstPeriodId, DepartmentId, null, null, null, 1000m, BudgetCategory.OperatingExpense),
            new BudgetLineRequest(
                fixture.ExpenseAccountId, fixture.SecondPeriodId, null, null, null, null, 500m, BudgetCategory.OperatingExpense),
            new BudgetLineRequest(
                fixture.RevenueAccountId, fixture.FirstPeriodId, null, null, null, null, 4000m, BudgetCategory.Revenue)
        ]));

        // Expense: 800 posted in period 1, 100 in period 2. Revenue: 3000 posted in period 1.
        await SeedLedgerBalanceAsync(fixture.ExpenseAccountId, fixture.FirstPeriodId, 800m, 0m, AccountGroup.Expense);
        await SeedLedgerBalanceAsync(fixture.ExpenseAccountId, fixture.SecondPeriodId, 100m, 0m, AccountGroup.Expense);
        await SeedLedgerBalanceAsync(fixture.RevenueAccountId, fixture.FirstPeriodId, 0m, 3000m, AccountGroup.Revenue);

        return (definitionId, fixture);
    }

    [Fact]
    public async Task BudgetVsActual_Should_GroupByAccount_And_JoinLedgerBalanceActuals()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, null, null, null));

        result.VersionNumber.Should().Be(1);
        result.Rows.Should().HaveCount(2);

        var expense = result.Rows.Single(r => r.AccountId == fixture.ExpenseAccountId);
        expense.BudgetAmount.Should().Be(1500m);
        expense.ActualAmount.Should().Be(900m, "Expense nets Debit - Credit across both budgeted Periods");
        expense.AccountGroup.Should().Be(nameof(AccountGroup.Expense));

        var revenue = result.Rows.Single(r => r.AccountId == fixture.RevenueAccountId);
        revenue.BudgetAmount.Should().Be(4000m);
        revenue.ActualAmount.Should().Be(3000m, "Revenue nets Credit - Debit");

        result.TotalBudgetAmount.Should().Be(5500m);
        result.TotalActualAmount.Should().Be(3900m);
    }

    [Fact]
    public async Task BudgetVsActual_Should_NarrowToOneFiscalPeriod_When_Filtered()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, fixture.SecondPeriodId, null, null));

        var expense = result.Rows.Single();
        expense.AccountId.Should().Be(fixture.ExpenseAccountId);
        expense.BudgetAmount.Should().Be(500m);
        expense.ActualAmount.Should().Be(100m);
    }

    [Fact]
    public async Task BudgetVsActual_Should_NarrowTheBudgetSide_When_DepartmentFiltered()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, null, DepartmentId, null));

        var expense = result.Rows.Single();
        expense.AccountId.Should().Be(fixture.ExpenseAccountId);
        expense.BudgetAmount.Should().Be(1000m, "only the Department-tagged Line is in scope");
        expense.ActualAmount.Should().Be(800m, "LedgerBalance carries no Department dimension - Actual stays at the Account/Period grain");
    }

    [Fact]
    public async Task BudgetVsActual_Should_NarrowToOneCategory_When_Filtered()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, null, null, BudgetCategory.Revenue));

        result.Rows.Single().AccountId.Should().Be(fixture.RevenueAccountId);
        result.TotalBudgetAmount.Should().Be(4000m);
    }

    [Fact]
    public async Task BudgetVsActual_Should_ReportZeroActual_When_NoLedgerBalanceExists()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Unposted", fixture.FiscalYearId, BudgetScenario.Baseline, null));
        await sender.Send(new AllocateLinesCommand(definitionId, [
            new BudgetLineRequest(fixture.ExpenseAccountId, fixture.FirstPeriodId, null, null, null, null, 700m, BudgetCategory.Other)
        ]));

        var vsActual = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, null, null, null));
        var utilization = await sender.Send(new GetBudgetUtilizationQuery(definitionId, null, null, null, null));
        var variance = await sender.Send(new GetBudgetVarianceQuery(definitionId, null, null, null, null));

        vsActual.Rows.Single().ActualAmount.Should().Be(0m);
        utilization.Rows.Single().UtilizationPercentage.Should().Be(0m);
        variance.Rows.Single().VarianceAmount.Should().Be(-700m);
        variance.Rows.Single().VariancePercentage.Should().Be(-100m);
    }

    [Fact]
    public async Task Utilization_Should_Be_ActualOverBudget_AsPercentage()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetUtilizationQuery(definitionId, null, null, null, null));

        result.Rows.Single(r => r.AccountId == fixture.ExpenseAccountId).UtilizationPercentage.Should().Be(60m);
        result.Rows.Single(r => r.AccountId == fixture.RevenueAccountId).UtilizationPercentage.Should().Be(75m);
        result.TotalUtilizationPercentage.Should().Be(70.91m);
    }

    [Fact]
    public async Task Variance_Should_Be_ActualMinusBudget_AbsoluteAndPercentage()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, fixture) = await ArrangeAsync(sender);

        var result = await sender.Send(new GetBudgetVarianceQuery(definitionId, null, null, null, null));

        var expense = result.Rows.Single(r => r.AccountId == fixture.ExpenseAccountId);
        expense.VarianceAmount.Should().Be(-600m);
        expense.VariancePercentage.Should().Be(-40m);

        var revenue = result.Rows.Single(r => r.AccountId == fixture.RevenueAccountId);
        revenue.VarianceAmount.Should().Be(-1000m);
        revenue.VariancePercentage.Should().Be(-25m);

        result.TotalVarianceAmount.Should().Be(-1600m);
        result.TotalVariancePercentage.Should().Be(-29.09m);
    }

    [Fact]
    public async Task ComparisonQueries_Should_Agree_On_TheSameTwoNumbers()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (definitionId, _) = await ArrangeAsync(sender);

        var vsActual = await sender.Send(new GetBudgetVsActualQuery(definitionId, null, null, null, null));
        var utilization = await sender.Send(new GetBudgetUtilizationQuery(definitionId, null, null, null, null));
        var variance = await sender.Send(new GetBudgetVarianceQuery(definitionId, null, null, null, null));

        utilization.TotalBudgetAmount.Should().Be(vsActual.TotalBudgetAmount);
        utilization.TotalActualAmount.Should().Be(vsActual.TotalActualAmount);
        variance.TotalBudgetAmount.Should().Be(vsActual.TotalBudgetAmount);
        variance.TotalActualAmount.Should().Be(vsActual.TotalActualAmount);
    }
}
