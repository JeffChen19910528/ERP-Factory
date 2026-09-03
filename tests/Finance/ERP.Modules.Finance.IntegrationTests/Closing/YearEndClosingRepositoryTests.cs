using ERP.Modules.Finance.Domain.Closing;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Round-trip persistence for the flat YearEndClosing aggregate and its own Business Rule 2/9
/// HasPendingAttemptAsync query, mirroring PeriodClosingRepositoryTests.</summary>
public sealed class YearEndClosingRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly YearEndClosingRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();

    public YearEndClosingRepositoryTests() => _repository = new YearEndClosingRepository(_factory.Context);

    private static YearEndClosing CreateYearEndClosing(ClosingType closingType = ClosingType.YearClose, Guid? fiscalYearId = null) =>
        YearEndClosing.Create(TenantId, CompanyId, fiscalYearId ?? FiscalYearId, closingType, "Year-end close", ActorId);

    private async Task SaveAndClearAsync()
    {
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var yearEndClosing = CreateYearEndClosing();
        _repository.Add(yearEndClosing);
        await SaveAndClearAsync();

        var loaded = await _repository.GetByIdAsync(yearEndClosing.Id);

        loaded.Should().NotBeNull();
        loaded!.FiscalYearId.Should().Be(FiscalYearId);
        loaded.ClosingType.Should().Be(ClosingType.YearClose);
        loaded.Status.Should().Be(ClosingStatus.Draft);
        loaded.Reason.Should().Be("Year-end close");
    }

    [Fact]
    public async Task Update_Should_Persist_FullLifecycle_ToExecuted()
    {
        var yearEndClosing = CreateYearEndClosing();
        _repository.Add(yearEndClosing);
        await SaveAndClearAsync();

        var reloaded = (await _repository.GetByIdAsync(yearEndClosing.Id))!;
        reloaded.Submit(ActorId);
        reloaded.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        var pending = await _repository.GetByIdAsync(yearEndClosing.Id);
        pending!.Status.Should().Be(ClosingStatus.PendingApproval);

        pending.Approve(ActorId);
        pending.Execute(ActorId);
        _repository.Update(pending);
        await SaveAndClearAsync();

        var executed = await _repository.GetByIdAsync(yearEndClosing.Id);
        executed!.Status.Should().Be(ClosingStatus.Executed);
    }

    [Fact]
    public async Task Update_Should_Persist_RejectedRow_With_RejectionReason()
    {
        var yearEndClosing = CreateYearEndClosing();
        yearEndClosing.Submit(ActorId);
        yearEndClosing.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        _repository.Add(yearEndClosing);
        await SaveAndClearAsync();

        var reloaded = (await _repository.GetByIdAsync(yearEndClosing.Id))!;
        reloaded.Reject("Not every Period is Closed yet.", ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        var rejected = await _repository.GetByIdAsync(yearEndClosing.Id);
        rejected!.Status.Should().Be(ClosingStatus.Rejected);
        rejected.RejectionReason.Should().Be("Not every Period is Closed yet.");
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_Return_MatchingRow()
    {
        var yearEndClosing = CreateYearEndClosing();
        yearEndClosing.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        yearEndClosing.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(yearEndClosing);
        await SaveAndClearAsync();

        var found = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(yearEndClosing.Id);
    }

    [Fact]
    public async Task HasPendingAttemptAsync_Should_ReturnTrue_Only_When_PendingApprovalRowExists()
    {
        var draft = CreateYearEndClosing();
        _repository.Add(draft);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(CompanyId, FiscalYearId)).Should().BeFalse();

        var reloaded = (await _repository.GetByIdAsync(draft.Id))!;
        reloaded.Submit(ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(CompanyId, FiscalYearId)).Should().BeTrue();
    }

    [Fact]
    public async Task HasPendingAttemptAsync_Should_ReturnFalse_For_DifferentCompany()
    {
        var otherCompanyId = Guid.NewGuid();
        var draft = CreateYearEndClosing();
        draft.Submit(ActorId);
        _repository.Add(draft);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(otherCompanyId, FiscalYearId)).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
