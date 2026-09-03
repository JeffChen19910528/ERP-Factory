using ERP.Modules.Finance.Domain.Closing;
using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Round-trip persistence for PeriodClosing, including its owned ClosingChecklistItem collection and
/// its own Business Rule 2/9 (HasPendingAttemptAsync) and Year-End readiness
/// (HasExecutedPeriodCloseForEveryPeriodAsync) query methods - mirrors the repository test pattern established
/// for other Finance aggregates with owned collections.</summary>
public sealed class PeriodClosingRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly PeriodClosingRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();

    private static readonly IReadOnlyList<(ClosingChecklistItemType, ClosingChecklistResult, string)> Checklist =
    [
        (ClosingChecklistItemType.NoDraftJournalEntries, ClosingChecklistResult.Passed, "No draft journal entries."),
        (ClosingChecklistItemType.NoPendingFixedAssetTransactions, ClosingChecklistResult.Failed, "1 pending transaction."),
        (ClosingChecklistItemType.ExchangeDifferencePosted, ClosingChecklistResult.NotApplicable, "Not applicable this sprint.")
    ];

    public PeriodClosingRepositoryTests() => _repository = new PeriodClosingRepository(_factory.Context);

    private static PeriodClosing CreatePeriodClosing(Guid? fiscalPeriodId = null, Guid? companyId = null) =>
        PeriodClosing.Create(
            TenantId, companyId ?? CompanyId, fiscalPeriodId ?? FiscalPeriodId, FiscalYearId, ClosingType.PeriodClose, "Month-end close",
            Checklist, ActorId);

    private async Task SaveAndClearAsync()
    {
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_HeaderAndOwnedChecklist()
    {
        var periodClosing = CreatePeriodClosing();
        _repository.Add(periodClosing);
        await SaveAndClearAsync();

        var loaded = await _repository.GetByIdAsync(periodClosing.Id);

        loaded.Should().NotBeNull();
        loaded!.FiscalPeriodId.Should().Be(FiscalPeriodId);
        loaded.FiscalYearId.Should().Be(FiscalYearId);
        loaded.ClosingType.Should().Be(ClosingType.PeriodClose);
        loaded.Status.Should().Be(ClosingStatus.Draft);
        loaded.Reason.Should().Be("Month-end close");
        loaded.Checklist.Should().HaveCount(3);
        loaded.HasExceptions.Should().BeFalse();
        loaded.Checklist.Should().Contain(i => i.ItemType == ClosingChecklistItemType.NoPendingFixedAssetTransactions && i.Result == ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task Update_Should_Persist_OverrideJustification_On_OwnedChecklistItem()
    {
        var periodClosing = CreatePeriodClosing();
        _repository.Add(periodClosing);
        await SaveAndClearAsync();

        var reloaded = (await _repository.GetByIdAsync(periodClosing.Id))!;
        var failedItem = reloaded.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        reloaded.ApplyChecklistOverride(failedItem.Id, "Approved by controller.", ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        var final = await _repository.GetByIdAsync(periodClosing.Id);

        final!.HasExceptions.Should().BeTrue();
        final.Checklist.Single(i => i.Id == failedItem.Id).OverrideJustification.Should().Be("Approved by controller.");
    }

    [Fact]
    public async Task Update_Should_Persist_StatusTransitions()
    {
        var periodClosing = CreatePeriodClosing();
        var failedItem = periodClosing.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        periodClosing.ApplyChecklistOverride(failedItem.Id, "Approved.", ActorId);
        _repository.Add(periodClosing);
        await SaveAndClearAsync();

        var reloaded = (await _repository.GetByIdAsync(periodClosing.Id))!;
        reloaded.Submit(FiscalPeriodStatus.Open, ActorId);
        reloaded.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        var pending = await _repository.GetByIdAsync(periodClosing.Id);
        pending!.Status.Should().Be(ClosingStatus.PendingApproval);
        pending.WorkflowInstanceId.Should().NotBeNull();

        pending.Approve(ActorId);
        pending.Execute(ActorId);
        _repository.Update(pending);
        await SaveAndClearAsync();

        var executed = await _repository.GetByIdAsync(periodClosing.Id);
        executed!.Status.Should().Be(ClosingStatus.Executed);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_Return_MatchingRow()
    {
        var periodClosing = CreatePeriodClosing();
        var failedItem = periodClosing.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        periodClosing.ApplyChecklistOverride(failedItem.Id, "Approved.", ActorId);
        periodClosing.Submit(FiscalPeriodStatus.Open, ActorId);
        var workflowInstanceId = Guid.NewGuid();
        periodClosing.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(periodClosing);
        await SaveAndClearAsync();

        var found = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(periodClosing.Id);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_ReturnNull_When_NoMatch() =>
        (await _repository.GetByWorkflowInstanceIdAsync(Guid.NewGuid())).Should().BeNull();

    [Fact]
    public async Task HasPendingAttemptAsync_Should_ReturnTrue_Only_When_PendingApprovalRowExists()
    {
        var draft = CreatePeriodClosing();
        _repository.Add(draft);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(CompanyId, FiscalPeriodId)).Should().BeFalse("a Draft attempt is not yet Pending.");

        var reloaded = (await _repository.GetByIdAsync(draft.Id))!;
        var failedItem = reloaded.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        reloaded.ApplyChecklistOverride(failedItem.Id, "Approved.", ActorId);
        reloaded.Submit(FiscalPeriodStatus.Open, ActorId);
        _repository.Update(reloaded);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(CompanyId, FiscalPeriodId)).Should().BeTrue();
    }

    [Fact]
    public async Task HasPendingAttemptAsync_Should_ReturnFalse_For_DifferentCompany()
    {
        var otherCompanyId = Guid.NewGuid();
        var draft = CreatePeriodClosing();
        var failedItem = draft.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        draft.ApplyChecklistOverride(failedItem.Id, "Approved.", ActorId);
        draft.Submit(FiscalPeriodStatus.Open, ActorId);
        _repository.Add(draft);
        await SaveAndClearAsync();

        (await _repository.HasPendingAttemptAsync(otherCompanyId, FiscalPeriodId)).Should().BeFalse();
    }

    [Fact]
    public async Task HasExecutedPeriodCloseForEveryPeriodAsync_Should_ReturnTrue_When_EmptyPeriodList() =>
        (await _repository.HasExecutedPeriodCloseForEveryPeriodAsync(CompanyId, [])).Should().BeTrue();

    [Fact]
    public async Task HasExecutedPeriodCloseForEveryPeriodAsync_Should_ReturnFalse_When_OnePeriodMissingExecutedRow()
    {
        var periodA = Guid.NewGuid();
        var periodB = Guid.NewGuid();
        var closingA = CreatePeriodClosing(periodA);
        var failedItem = closingA.Checklist.Single(i => i.Result == ClosingChecklistResult.Failed);
        closingA.ApplyChecklistOverride(failedItem.Id, "ok", ActorId);
        closingA.Submit(FiscalPeriodStatus.Open, ActorId);
        closingA.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        closingA.Approve(ActorId);
        closingA.Execute(ActorId);
        _repository.Add(closingA);
        await SaveAndClearAsync();

        (await _repository.HasExecutedPeriodCloseForEveryPeriodAsync(CompanyId, [periodA, periodB])).Should().BeFalse();
        (await _repository.HasExecutedPeriodCloseForEveryPeriodAsync(CompanyId, [periodA])).Should().BeTrue();
    }

    public void Dispose() => _factory.Dispose();
}
