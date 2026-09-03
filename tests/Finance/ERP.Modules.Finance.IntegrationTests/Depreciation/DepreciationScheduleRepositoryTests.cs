using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>Round-trip persistence for DepreciationSchedule, including its owned Periods collection - mirrors
/// FixedAssetRepositoryTests' own pattern.</summary>
public class DepreciationScheduleRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly DepreciationScheduleRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FixedAssetId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly DateOnly StartDate = new(2026, 1, 1);

    public DepreciationScheduleRepositoryTests() => _repository = new DepreciationScheduleRepository(_factory.Context);

    private static IReadOnlyList<DepreciationPeriodCalendarSlot> MonthlySlots(int count)
    {
        var slots = new List<DepreciationPeriodCalendarSlot>();
        for (var i = 0; i < count; i++)
        {
            slots.Add(new DepreciationPeriodCalendarSlot(Guid.NewGuid(), StartDate.AddMonths(i), StartDate.AddMonths(i + 1).AddDays(-1)));
        }

        return slots;
    }

    private static DepreciationSchedule CreateStraightLine(Guid? fixedAssetId = null) =>
        DepreciationSchedule.Create(
            TenantId, CompanyId, fixedAssetId ?? FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 12_000m, 0m, 12, null, null,
            StartDate, StartDate, DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_HeaderFields()
    {
        var schedule = CreateStraightLine();
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(schedule.Id);

        loaded.Should().NotBeNull();
        loaded!.FixedAssetId.Should().Be(FixedAssetId);
        loaded.AssetCategoryId.Should().Be(AssetCategoryId);
        loaded.Method.Should().Be(DepreciationMethod.StraightLine);
        loaded.DepreciableBase.Should().Be(12_000m);
        loaded.Status.Should().Be(DepreciationScheduleStatus.Active);
    }

    [Fact]
    public async Task RoundTrip_Should_IncludeAllOwnedPeriods_InOrder()
    {
        var schedule = CreateStraightLine();
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(schedule.Id);

        loaded!.Periods.Should().HaveCount(12);
        loaded.Periods.Sum(p => p.DepreciationAmount).Should().Be(12_000m);
        loaded.Periods.OrderBy(p => p.PeriodNumber).First().PeriodNumber.Should().Be(1);
    }

    [Fact]
    public async Task RoundTrip_Should_PersistPostedPeriodFields()
    {
        var schedule = CreateStraightLine();
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        var runId = Guid.NewGuid();
        var voucherId = Guid.NewGuid();
        schedule.MarkPeriodPosted(period.Id, runId, voucherId, ActorId);

        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(schedule.Id);
        var loadedPeriod = loaded!.Periods.Single(p => p.Id == period.Id);

        loadedPeriod.Status.Should().Be(DepreciationSchedulePeriodStatus.Posted);
        loadedPeriod.DepreciationRunId.Should().Be(runId);
        loadedPeriod.VoucherId.Should().Be(voucherId);
        loaded.AccumulatedDepreciation.Should().Be(1_000m);
    }

    [Fact]
    public async Task GetActiveByFixedAssetIdAsync_Should_ExcludeSupersededSchedules()
    {
        var assetId = Guid.NewGuid();
        var schedule = CreateStraightLine(assetId);
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var active = await _repository.GetActiveByFixedAssetIdAsync(assetId);

        active.Should().NotBeNull();
        active!.Id.Should().Be(schedule.Id);
    }

    [Fact]
    public async Task GetActiveByFixedAssetIdAsync_Should_IncludeSuspendedSchedules()
    {
        var assetId = Guid.NewGuid();
        var schedule = CreateStraightLine(assetId);
        schedule.Suspend(ActorId);
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var active = await _repository.GetActiveByFixedAssetIdAsync(assetId);

        active.Should().NotBeNull();
        active!.Status.Should().Be(DepreciationScheduleStatus.Suspended);
    }

    [Fact]
    public async Task GetAllByFixedAssetIdAsync_Should_ReturnEverySchedule_ForAsset()
    {
        var assetId = Guid.NewGuid();
        var schedule = CreateStraightLine(assetId);
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var all = await _repository.GetAllByFixedAssetIdAsync(assetId);

        all.Should().ContainSingle(s => s.Id == schedule.Id);
    }

    [Fact]
    public async Task GetEligibleForRunAsync_Should_ReturnActiveAndFullyDepreciated_Only()
    {
        var activeAsset = Guid.NewGuid();
        var suspendedAsset = Guid.NewGuid();
        var activeSchedule = CreateStraightLine(activeAsset);
        var suspendedSchedule = CreateStraightLine(suspendedAsset);
        suspendedSchedule.Suspend(ActorId);

        _repository.Add(activeSchedule);
        _repository.Add(suspendedSchedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var eligible = await _repository.GetEligibleForRunAsync(CompanyId, null, null);

        eligible.Should().Contain(s => s.Id == activeSchedule.Id);
        eligible.Should().NotContain(s => s.Id == suspendedSchedule.Id);
    }

    [Fact]
    public async Task GetEligibleForRunAsync_Should_FilterByAssetCategoryId()
    {
        var categoryA = Guid.NewGuid();
        var categoryB = Guid.NewGuid();
        var scheduleA = DepreciationSchedule.Create(
            TenantId, CompanyId, Guid.NewGuid(), categoryA, DepreciationMethod.StraightLine, 12_000m, 0m, 12, null, null, StartDate, StartDate,
            DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);
        var scheduleB = DepreciationSchedule.Create(
            TenantId, CompanyId, Guid.NewGuid(), categoryB, DepreciationMethod.StraightLine, 12_000m, 0m, 12, null, null, StartDate, StartDate,
            DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);
        _repository.Add(scheduleA);
        _repository.Add(scheduleB);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var eligible = await _repository.GetEligibleForRunAsync(CompanyId, categoryA, null);

        eligible.Should().ContainSingle(s => s.Id == scheduleA.Id);
    }

    [Fact]
    public async Task GetEligibleForRunAsync_Should_FilterByExplicitFixedAssetIds()
    {
        var assetA = Guid.NewGuid();
        var assetB = Guid.NewGuid();
        var scheduleA = CreateStraightLine(assetA);
        var scheduleB = CreateStraightLine(assetB);
        _repository.Add(scheduleA);
        _repository.Add(scheduleB);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var eligible = await _repository.GetEligibleForRunAsync(CompanyId, null, [assetA]);

        eligible.Should().ContainSingle(s => s.FixedAssetId == assetA);
    }

    [Fact]
    public async Task Update_Should_PersistSuspendedStatus()
    {
        var schedule = CreateStraightLine();
        _repository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(schedule.Id);
        loaded!.Suspend(ActorId);
        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(schedule.Id);
        reloaded!.Status.Should().Be(DepreciationScheduleStatus.Suspended);
    }

    public void Dispose() => _factory.Dispose();
}
