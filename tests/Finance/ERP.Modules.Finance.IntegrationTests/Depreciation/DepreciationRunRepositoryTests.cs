using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>Round-trip persistence for DepreciationRun, including its owned Lines collection - mirrors
/// DepreciationScheduleRepositoryTests' own pattern.</summary>
public class DepreciationRunRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly DepreciationRunRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly RunDate = new(2026, 1, 1);

    public DepreciationRunRepositoryTests() => _repository = new DepreciationRunRepository(_factory.Context);

    private static IReadOnlyList<DepreciationRunLineInput> OneEligibleLine() =>
    [
        new DepreciationRunLineInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1_000m, DepreciationRunLineOutcome.Eligible, null, null)
    ];

    private static DepreciationRun CreateDraft(string runNumber = "DEP-2026-000001") =>
        DepreciationRun.Create(
            TenantId, CompanyId, runNumber, FiscalPeriodId, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [], OneEligibleLine(),
            ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_HeaderFields()
    {
        var run = CreateDraft();
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(run.Id);

        loaded.Should().NotBeNull();
        loaded!.RunNumber.Should().Be("DEP-2026-000001");
        loaded.FiscalPeriodId.Should().Be(FiscalPeriodId);
        loaded.Status.Should().Be(DepreciationRunStatus.Draft);
    }

    [Fact]
    public async Task RoundTrip_Should_IncludeOwnedLines()
    {
        var lineInputs = OneEligibleLine();
        var run = DepreciationRun.Create(
            TenantId, CompanyId, "DEP-2026-000002", FiscalPeriodId, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [], lineInputs,
            ActorId);
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(run.Id);

        loaded!.Lines.Should().ContainSingle();
        var line = loaded.Lines.Single();
        line.FixedAssetId.Should().Be(lineInputs[0].FixedAssetId);
        line.DepreciationAmount.Should().Be(1_000m);
        line.Outcome.Should().Be(DepreciationRunLineOutcome.Eligible);
    }

    [Fact]
    public async Task RoundTrip_Should_PersistScopeAssetIdsCsv_AsScopeAssetIds()
    {
        var assetIds = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var run = DepreciationRun.Create(
            TenantId, CompanyId, "DEP-2026-000003", FiscalPeriodId, RunDate, DepreciationRunScopeType.ExplicitAssets, null, assetIds,
            OneEligibleLine(), ActorId);
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(run.Id);

        loaded!.ScopeType.Should().Be(DepreciationRunScopeType.ExplicitAssets);
        loaded.ScopeAssetIds.Should().BeEquivalentTo(assetIds);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindRun()
    {
        var run = CreateDraft("DEP-2026-000004");
        run.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        run.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(run.Id);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnNull_When_NotFound()
    {
        var loaded = await _repository.GetByWorkflowInstanceIdAsync(Guid.NewGuid());

        loaded.Should().BeNull();
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_DetectDuplicates()
    {
        var run = CreateDraft("DEP-2026-DUP");
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "DEP-2026-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "DEP-2026-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "DEP-2026-DUP", run.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_BeScopedToCompany()
    {
        var run = CreateDraft("DEP-2026-SCOPED");
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(Guid.NewGuid(), "DEP-2026-SCOPED")).Should().BeFalse();
    }

    [Fact]
    public async Task Update_Should_PersistPostedStatus_And_LineOutcome()
    {
        var run = CreateDraft("DEP-2026-000005");
        _repository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(run.Id);
        loaded!.Submit(ActorId);
        var voucherId = Guid.NewGuid();
        var periodId = Guid.NewGuid();
        loaded.MarkLinePosted(loaded.Lines.Single().Id, voucherId, periodId, ActorId);
        loaded.Post(voucherId, ActorId);
        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(run.Id);
        reloaded!.Status.Should().Be(DepreciationRunStatus.Posted);
        reloaded.Lines.Single().Outcome.Should().Be(DepreciationRunLineOutcome.Posted);
        reloaded.Lines.Single().VoucherId.Should().Be(voucherId);
    }

    public void Dispose() => _factory.Dispose();
}
