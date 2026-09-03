using ERP.Modules.Finance.Application.Closing.Commands.CreateYearEndClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitYearEndClosing;
using ERP.Modules.Finance.Application.Closing.Queries.GetPeriodClosingById;
using ERP.Modules.Finance.Application.Closing.Queries.GetYearEndClosingById;
using ERP.Modules.Finance.Application.Closing.Queries.RunYearEndClosingReadinessQuery;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Domain.Closing;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Cross-company isolation (IDOR) on every caller-suppliable-id load path for PeriodClosing/
/// YearEndClosing - mirrors FixedAssetCompanyGuardTests exactly: a Company B user must be rejected with
/// EntityNotFoundException, never leaking existence information (Business Rule 10,
/// docs/specifications/usecases/finance/FinancialClosing.md).</summary>
public sealed class ClosingCompanyGuardTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly PeriodClosingRepository _periodClosingRepository;
    private readonly YearEndClosingRepository _yearEndClosingRepository;
    private readonly FiscalYearRepository _fiscalYearRepository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyA = Guid.NewGuid();
    private static readonly Guid CompanyB = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();

    private readonly ICurrentUserContext _companyBUser = new FakeCurrentUserContext(TenantId, CompanyB, ActorId, "Bob");
    private readonly IUnitOfWork _unitOfWork;

    public ClosingCompanyGuardTests()
    {
        _periodClosingRepository = new PeriodClosingRepository(_factory.Context);
        _yearEndClosingRepository = new YearEndClosingRepository(_factory.Context);
        _fiscalYearRepository = new FiscalYearRepository(_factory.Context);
        _unitOfWork = new FinanceUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
    }

    private static PeriodClosing CompanyAPeriodClosing() =>
        PeriodClosing.Create(
            TenantId, CompanyA, FiscalPeriodId, FiscalYearId, ClosingType.PeriodClose, "Month-end close",
            [(ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Passed, "ok")], ActorId);

    private static YearEndClosing CompanyAYearEndClosing() =>
        YearEndClosing.Create(TenantId, CompanyA, FiscalYearId, ClosingType.YearClose, "Year-end close", ActorId);

    private async Task<Guid> SeedCompanyAPeriodClosingAsync()
    {
        var closing = CompanyAPeriodClosing();
        _periodClosingRepository.Add(closing);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return closing.Id;
    }

    private async Task<Guid> SeedCompanyAYearEndClosingAsync()
    {
        var closing = CompanyAYearEndClosing();
        _yearEndClosingRepository.Add(closing);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return closing.Id;
    }

    private async Task<Guid> SeedCompanyAFiscalYearAsync()
    {
        var fiscalYear = ERP.Modules.Finance.Domain.FiscalYears.FiscalYear.Open(
            TenantId, CompanyA, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId);
        _fiscalYearRepository.Add(fiscalYear);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return fiscalYear.Id;
    }

    [Fact]
    public void PeriodClosing_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var closing = CompanyAPeriodClosing();

        var act = () => ERP.Modules.Finance.Application.Closing.Services.PeriodClosingCompanyGuard.EnsureBelongsToCompany(closing, CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void YearEndClosing_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var closing = CompanyAYearEndClosing();

        var act = () => ERP.Modules.Finance.Application.Closing.Services.YearEndClosingCompanyGuard.EnsureBelongsToCompany(closing, CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetPeriodClosingById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var id = await SeedCompanyAPeriodClosingAsync();
        var handler = new GetPeriodClosingByIdQueryHandler(_periodClosingRepository, _companyBUser);

        var act = () => handler.Handle(new GetPeriodClosingByIdQuery(id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SubmitPeriodClosing_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var id = await SeedCompanyAPeriodClosingAsync();
        var handler = new SubmitPeriodClosingCommandHandler(
            _periodClosingRepository, _fiscalYearRepository, Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new SubmitPeriodClosingCommand(id, null, ClosingType.PeriodClose), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetYearEndClosingById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var id = await SeedCompanyAYearEndClosingAsync();
        var handler = new GetYearEndClosingByIdQueryHandler(_yearEndClosingRepository, _companyBUser);

        var act = () => handler.Handle(new GetYearEndClosingByIdQuery(id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task SubmitYearEndClosing_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var id = await SeedCompanyAYearEndClosingAsync();
        var handler = new SubmitYearEndClosingCommandHandler(_yearEndClosingRepository, Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new SubmitYearEndClosingCommand(id, ClosingType.YearClose), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task RunYearEndClosingReadiness_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var fiscalYearId = await SeedCompanyAFiscalYearAsync();
        var handler = new RunYearEndClosingReadinessQueryHandler(_fiscalYearRepository, _periodClosingRepository, _companyBUser);

        var act = () => handler.Handle(new RunYearEndClosingReadinessQuery(fiscalYearId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CreateYearEndClosing_Should_Throw_NotFound_When_FiscalYearBelongsToAnotherCompany()
    {
        var fiscalYearId = await SeedCompanyAFiscalYearAsync();
        var handler = new CreateYearEndClosingCommandHandler(_yearEndClosingRepository, _fiscalYearRepository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(
            new CreateYearEndClosingCommand(fiscalYearId, ClosingType.YearClose, "Year-end close"), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _factory.Dispose();
}
