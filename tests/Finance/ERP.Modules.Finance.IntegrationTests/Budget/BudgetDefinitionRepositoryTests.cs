using ERP.Modules.Finance.Domain.Budget;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

public class BudgetDefinitionRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly BudgetDefinitionRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();

    public BudgetDefinitionRepositoryTests() => _repository = new BudgetDefinitionRepository(_factory.Context);

    private static BudgetLineInput Line(decimal amount = 100m) =>
        new(AccountId, FiscalPeriodId, null, "CC-100", "PRJ-1", null, amount, BudgetCategory.OperatingExpense);

    private static BudgetDefinition CreateDefinition(string name = "FY2026 Operating Budget") =>
        BudgetDefinition.Create(TenantId, CompanyId, name, FiscalYearId, BudgetScenario.Baseline, "Test", ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithVersionsAndLines()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(250m), ActorId);
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(definition.Id);

        loaded.Should().NotBeNull();
        loaded!.Name.Should().Be("FY2026 Operating Budget");
        loaded.Scenario.Should().Be(BudgetScenario.Baseline);
        loaded.Status.Should().Be(BudgetDefinitionStatus.Draft);
        loaded.Versions.Should().HaveCount(1);

        var line = loaded.CurrentVersion.Lines.Single();
        line.Amount.Should().Be(250m);
        line.CostCenter.Should().Be("CC-100");
        line.Project.Should().Be("PRJ-1");
        line.Category.Should().Be(BudgetCategory.OperatingExpense);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindDefinition()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        definition.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(definition.Id);
    }

    [Fact]
    public async Task ExistsWithNameInCompanyAsync_Should_ScopeToCompanyAndFiscalYear()
    {
        var definition = CreateDefinition("FY2026 Capex");
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNameInCompanyAsync(CompanyId, "FY2026 Capex", FiscalYearId)).Should().BeTrue();
        (await _repository.ExistsWithNameInCompanyAsync(CompanyId, "FY2026 Other", FiscalYearId)).Should().BeFalse();
        (await _repository.ExistsWithNameInCompanyAsync(Guid.NewGuid(), "FY2026 Capex", FiscalYearId)).Should().BeFalse();
        (await _repository.ExistsWithNameInCompanyAsync(CompanyId, "FY2026 Capex", Guid.NewGuid())).Should().BeFalse();
        (await _repository.ExistsWithNameInCompanyAsync(CompanyId, "FY2026 Capex", FiscalYearId, definition.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Revision_Should_Persist_SupersededVersion_AndItsLines()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(400m), ActorId);
        definition.Submit(ActorId);
        definition.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        definition.Approve(ActorId);
        definition.FreezeCurrentVersion(ActorId);
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        definition.CreateRevision(ActorId);
        _repository.Update(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(definition.Id);

        loaded!.Versions.Should().HaveCount(2);
        loaded.Versions.Single(v => v.VersionNumber == 1).Status.Should().Be(BudgetVersionStatus.Superseded);
        loaded.Versions.Single(v => v.VersionNumber == 1).Lines.Should().HaveCount(1, "no hard delete anywhere in this feature");
        loaded.CurrentVersion.VersionNumber.Should().Be(2);
        loaded.CurrentVersion.Lines.Single().Amount.Should().Be(400m);
    }

    /// <summary>Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion) works for
    /// BudgetDefinition - the Freeze-vs-AddLine race of Business Rule 13 surfaces as a standard EF Core
    /// concurrency conflict, not a Budget-specific mechanism.</summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var definition = CreateDefinition("FY2026 Concurrency");
        definition.AddLine(Line(), ActorId);
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await _repository.GetByIdAsync(definition.Id);
        tracked.Should().NotBeNull();

        tracked!.AddLine(Line(50m), ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(BudgetDefinition.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
