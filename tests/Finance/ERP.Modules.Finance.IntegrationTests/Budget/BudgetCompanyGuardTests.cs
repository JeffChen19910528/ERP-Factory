using ERP.Modules.Finance.Application.Budget.Commands.AddBudgetLine;
using ERP.Modules.Finance.Application.Budget.Commands.AllocateLines;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetRevision;
using ERP.Modules.Finance.Application.Budget.Commands.FreezeBudgetVersion;
using ERP.Modules.Finance.Application.Budget.Commands.SubmitBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetDefinitionById;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Domain.Budget;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

/// <summary>
/// Cross-company isolation for Budget. The dedicated IDOR regression test the spec's own Acceptance Criteria
/// demands (Business Rule 12): a Company B caller must not be able to load, edit, submit, freeze or revise
/// Company A's Budget Definition by id, and must be told Not Found rather than Forbidden so no existence
/// information leaks. Every handler is exercised for real against a Company B user context.
/// </summary>
public class BudgetCompanyGuardTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly BudgetDefinitionRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyA = Guid.NewGuid();
    private static readonly Guid CompanyB = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();

    private readonly ICurrentUserContext _companyBUser = new FakeCurrentUserContext(TenantId, CompanyB, ActorId, "Bob");
    private readonly IUnitOfWork _unitOfWork;

    public BudgetCompanyGuardTests()
    {
        _repository = new BudgetDefinitionRepository(_factory.Context);
        _unitOfWork = new FinanceUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
    }

    private static BudgetDefinition CompanyADefinition()
    {
        var definition = BudgetDefinition.Create(
            TenantId, CompanyA, "FY2026 Company A Budget", FiscalYearId, BudgetScenario.Baseline, null, ActorId);
        definition.AddLine(new BudgetLineInput(AccountId, FiscalPeriodId, null, null, null, null, 100m, BudgetCategory.Other), ActorId);
        return definition;
    }

    private async Task<Guid> SeedCompanyADefinitionAsync()
    {
        var definition = CompanyADefinition();
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
        return definition.Id;
    }

    private static BudgetLineRequest Line() =>
        new(AccountId, FiscalPeriodId, null, null, null, null, 100m, BudgetCategory.Other);

    private BudgetLineValidation LineValidation() =>
        new(Mock.Of<IAccountRepository>(), Mock.Of<IDepartmentValidationService>(), Mock.Of<ICurrencyValidationService>());

    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var definition = CompanyADefinition();

        var act = () => definition.EnsureBelongsToCompany(CompanyB);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var definition = CompanyADefinition();

        var act = () => definition.EnsureBelongsToCompany(CompanyA);

        act.Should().NotThrow();
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new GetBudgetDefinitionByIdQueryHandler(_repository, _companyBUser);

        var act = () => handler.Handle(new GetBudgetDefinitionByIdQuery(definitionId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AddLine_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new AddBudgetLineCommandHandler(
            _repository, Mock.Of<IFiscalYearRepository>(), LineValidation(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new AddBudgetLineCommand(definitionId, Line()), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AllocateLines_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new AllocateLinesCommandHandler(
            _repository, Mock.Of<IFiscalYearRepository>(), LineValidation(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new AllocateLinesCommand(definitionId, [Line()]), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new SubmitBudgetDefinitionCommandHandler(
            _repository, Mock.Of<IWorkflowService>(), _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new SubmitBudgetDefinitionCommand(definitionId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Freeze_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new FreezeBudgetVersionCommandHandler(_repository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new FreezeBudgetVersionCommand(definitionId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Revise_Should_Throw_NotFound_When_CalledByAnotherCompany()
    {
        var definitionId = await SeedCompanyADefinitionAsync();
        var handler = new CreateBudgetRevisionCommandHandler(_repository, _unitOfWork, _companyBUser);

        var act = () => handler.Handle(new CreateBudgetRevisionCommand(definitionId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _factory.Dispose();
}
