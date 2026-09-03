using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Depreciation.Commands.ReverseDepreciationPeriod;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.SuspendDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationRunById;
using ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationScheduleById;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>
/// Cross-company isolation for DepreciationSchedule/DepreciationRun - mirrors FixedAssetCompanyGuardTests
/// exactly: every handler with a caller-suppliable id is exercised for real against a Company B user context
/// and must reject with EntityNotFoundException (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Business Rule 9, Acceptance Criterion 7).
/// </summary>
public class DepreciationCompanyGuardTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly DepreciationScheduleRepository _scheduleRepository;
    private readonly DepreciationRunRepository _runRepository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyA = Guid.NewGuid();
    private static readonly Guid CompanyB = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FixedAssetId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly StartDate = new(2026, 1, 1);
    private static readonly DateOnly RunDate = new(2026, 1, 1);

    private readonly ICurrentUserContext _companyBUser = new FakeCurrentUserContext(TenantId, CompanyB, ActorId, "Bob");
    private readonly IUnitOfWork _unitOfWork;

    public DepreciationCompanyGuardTests()
    {
        _scheduleRepository = new DepreciationScheduleRepository(_factory.Context);
        _runRepository = new DepreciationRunRepository(_factory.Context);
        _unitOfWork = new FinanceUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
    }

    private static IReadOnlyList<DepreciationPeriodCalendarSlot> MonthlySlots(int count)
    {
        var slots = new List<DepreciationPeriodCalendarSlot>();
        for (var i = 0; i < count; i++)
        {
            slots.Add(new DepreciationPeriodCalendarSlot(Guid.NewGuid(), StartDate.AddMonths(i), StartDate.AddMonths(i + 1).AddDays(-1)));
        }

        return slots;
    }

    private static DepreciationSchedule CompanyASchedule() =>
        DepreciationSchedule.Create(
            TenantId, CompanyA, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 12_000m, 0m, 12, null, null, StartDate, StartDate,
            DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);

    private static DepreciationRun CompanyARun() =>
        DepreciationRun.Create(
            TenantId, CompanyA, "DEP-2026-000001", FiscalPeriodId, RunDate, DepreciationRunScopeType.AllEligibleAssets, null, [],
            [new DepreciationRunLineInput(FixedAssetId, Guid.NewGuid(), Guid.NewGuid(), 1_000m, DepreciationRunLineOutcome.Eligible, null, null)],
            ActorId);

    private async Task<Guid> SeedCompanyAScheduleAsync()
    {
        var schedule = CompanyASchedule();
        _scheduleRepository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return schedule.Id;
    }

    private async Task<(Guid ScheduleId, Guid PeriodId)> SeedCompanyAScheduleWithPostedPeriodAsync()
    {
        var schedule = CompanyASchedule();
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        _scheduleRepository.Add(schedule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return (schedule.Id, period.Id);
    }

    private async Task<Guid> SeedCompanyARunAsync()
    {
        var run = CompanyARun();
        _runRepository.Add(run);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return run.Id;
    }

    [Fact]
    public void DepreciationSchedule_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var schedule = CompanyASchedule();

        var act = () => schedule.EnsureBelongsToCompany(CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void DepreciationRun_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var run = CompanyARun();

        var act = () => run.EnsureBelongsToCompany(CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetDepreciationScheduleById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var scheduleId = await SeedCompanyAScheduleAsync();
        var handler = new GetDepreciationScheduleByIdQueryHandler(_scheduleRepository, _companyBUser);

        var act = () => handler.Handle(new GetDepreciationScheduleByIdQuery(scheduleId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetDepreciationRunById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var runId = await SeedCompanyARunAsync();
        var handler = new GetDepreciationRunByIdQueryHandler(_runRepository, _companyBUser);

        var act = () => handler.Handle(new GetDepreciationRunByIdQuery(runId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SuspendDepreciationSchedule_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var scheduleId = await SeedCompanyAScheduleAsync();
        var handler = new SuspendDepreciationScheduleCommandHandler(_scheduleRepository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new SuspendDepreciationScheduleCommand(scheduleId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SubmitDepreciationRun_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var runId = await SeedCompanyARunAsync();
        var handler = new SubmitDepreciationRunCommandHandler(_runRepository, Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new SubmitDepreciationRunCommand(runId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task ReverseDepreciationPeriod_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var (scheduleId, periodId) = await SeedCompanyAScheduleWithPostedPeriodAsync();
        var handler = new ReverseDepreciationPeriodCommandHandler(
            _scheduleRepository, Mock.Of<IFiscalYearRepository>(), Mock.Of<ISender>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new ReverseDepreciationPeriodCommand(scheduleId, periodId, RunDate), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _factory.Dispose();
}
