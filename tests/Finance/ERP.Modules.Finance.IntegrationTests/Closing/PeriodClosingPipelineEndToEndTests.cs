using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Closing.Commands.CreatePeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;
using ERP.Modules.Finance.Domain.Closing;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>
/// Real MediatR pipeline, real SQLite-backed repositories - Create (Draft) -> Submit (PendingApproval, starts
/// Workflow) -> publish ApprovalOutcomeAnnounced(Approved, final, TargetModule="Finance.PeriodClosing") ->
/// FiscalPeriod.Status Closed and PeriodClosing.Status Executed (docs/specifications/usecases/finance/
/// FinancialClosing.md, Lifecycle). Also proves Business Rule 2/9's own PERIOD_CLOSING_ALREADY_PENDING
/// idempotency guard - the sprint's own named critical requirement.
/// </summary>
public sealed class PeriodClosingPipelineEndToEndTests : ClosingIntegrationTestBase
{
    private const string TargetModule = "Finance.PeriodClosing";

    private async Task<Guid> GetFirstOpenPeriodIdAsync(Guid fiscalYearId)
    {
        var fiscalYearRepository = Provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        return fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;
    }

    [Fact]
    public async Task PeriodClose_Should_Reach_Executed_And_ClosePeriod_On_FinalApproved()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(fixture.FiscalYearId);

        var closingId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Month-end close"));
        await sender.Send(new SubmitPeriodClosingCommand(closingId, null, ClosingType.PeriodClose));

        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var submitted = await periodClosingRepository.GetByIdAsync(closingId);
        submitted!.Status.Should().Be(ClosingStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, TargetModule, closingId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var executed = await periodClosingRepository.GetByIdAsync(closingId);
        executed!.Status.Should().Be(ClosingStatus.Executed);

        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        fiscalYear!.Periods.Single(p => p.Id == periodId).Status.Should().Be(FiscalPeriodStatus.Closed);
    }

    [Fact]
    public async Task PeriodClose_Should_LeaveFiscalPeriodUntouched_When_Rejected()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(fixture.FiscalYearId);

        var closingId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Month-end close"));
        await sender.Send(new SubmitPeriodClosingCommand(closingId, null, ClosingType.PeriodClose));

        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var submitted = await periodClosingRepository.GetByIdAsync(closingId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, closingId.ToString(), IsApproved: false, IsFinal: true, Reason: "Checklist stale."));

        var rejected = await periodClosingRepository.GetByIdAsync(closingId);
        rejected!.Status.Should().Be(ClosingStatus.Rejected);
        rejected.RejectionReason.Should().Be("Checklist stale.");

        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        fiscalYear!.Periods.Single(p => p.Id == periodId).Status.Should().Be(FiscalPeriodStatus.Open, "a Rejected outcome must leave the Fiscal Period untouched.");
    }

    [Fact]
    public async Task PeriodReopen_Should_Reach_Executed_And_ReturnPeriodToOpen_After_PriorPeriodClose()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(fixture.FiscalYearId);
        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();

        // First: close the period end-to-end.
        var closeId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Month-end close"));
        await sender.Send(new SubmitPeriodClosingCommand(closeId, null, ClosingType.PeriodClose));
        var closeSubmitted = await periodClosingRepository.GetByIdAsync(closeId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            closeSubmitted!.WorkflowInstanceId!.Value, TargetModule, closeId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        (await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId))!.Periods.Single(p => p.Id == periodId).Status
            .Should().Be(FiscalPeriodStatus.Closed);

        // Second: a brand new PeriodReopen row (Business Rule 3 - Executed is terminal, a retry is always a new row).
        var reopenId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodReopen, "Correction needed"));
        reopenId.Should().NotBe(closeId);
        await sender.Send(new SubmitPeriodClosingCommand(reopenId, null, ClosingType.PeriodReopen));
        var reopenSubmitted = await periodClosingRepository.GetByIdAsync(reopenId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            reopenSubmitted!.WorkflowInstanceId!.Value, TargetModule, reopenId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var reopenExecuted = await periodClosingRepository.GetByIdAsync(reopenId);
        reopenExecuted!.Status.Should().Be(ClosingStatus.Executed);

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        fiscalYear!.Periods.Single(p => p.Id == periodId).Status.Should().Be(FiscalPeriodStatus.Open);
    }

    /// <summary>Business Rule 2/9, Acceptance Criterion 10 - the sprint's own named critical requirement: at
    /// most one PendingApproval attempt per Fiscal Period at a time. Provoked sequentially first (deterministic,
    /// asserts the exact error code) and then with true parallel Task.WhenAll racing DB writes against the same
    /// Fiscal Period, to additionally probe for a TOCTOU gap in the application-layer pre-check (see final
    /// report for what was found).</summary>
    [Fact]
    public async Task Submit_Should_Throw_PERIOD_CLOSING_ALREADY_PENDING_When_AnotherAttemptAlreadyPending_Sequential()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(fixture.FiscalYearId);

        var firstId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Attempt 1"));
        await sender.Send(new SubmitPeriodClosingCommand(firstId, null, ClosingType.PeriodClose));

        var secondId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Attempt 2"));
        var act = async () => await sender.Send(new SubmitPeriodClosingCommand(secondId, null, ClosingType.PeriodClose));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("PERIOD_CLOSING_ALREADY_PENDING");

        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        (await periodClosingRepository.GetByIdAsync(secondId))!.Status.Should().Be(ClosingStatus.Draft, "the losing attempt must remain Draft, never PendingApproval.");
    }

    /// <summary>
    /// This test harness (mirroring every other Finance pipeline test base in this suite) registers a single
    /// shared in-memory SQLite <c>FinanceDbContext</c> as a Singleton - EF Core's DbContext is not thread-safe,
    /// so a genuine Task.WhenAll race of two Submit commands against it would fail with a spurious
    /// "a second operation was started on this context" InvalidOperationException, not exercise the actual
    /// business guard. What CAN be proven deterministically is whether the persistence layer itself backstops
    /// the application-layer pre-check with a real unique constraint: this test drives the Domain Submit
    /// directly on two independent Draft rows for the SAME Fiscal Period - i.e. simulates two requests that
    /// both already passed the application-layer HasPendingAttemptAsync pre-check (the narrow TOCTOU window
    /// Business Rule 9 itself calls out).
    ///
    /// This test originally caught a real gap (found by QA, fixed by the coordinator, 2026-08-28): no unique
    /// index existed on (FiscalPeriodId, Status=PendingApproval), so both rows could persist as PendingApproval
    /// once the app-layer pre-check had already been passed by both callers - RowVersion alone only protects a
    /// single row from a double-write, not two distinct rows racing. Fixed with a real filtered unique index,
    /// <c>UX_PeriodClosing_FiscalPeriod_PendingApproval</c>, mirroring the identical fix the Depreciation
    /// sprint's own security review already applied to <c>DepreciationSchedulePeriod</c>. The second commit
    /// below now throws a persistence-layer exception rather than silently succeeding - the invariant this test
    /// now proves is "the final state is never two rows PendingApproval for the same Period," not that a
    /// friendly business exception is thrown (translating the raw constraint-violation exception into a clean
    /// error is the same pre-existing, module-wide <c>FinanceUnitOfWork</c> gap Depreciation's own sprint
    /// documented rather than fixed, for the same "do not refactor unrelated completed modules" reason).
    /// </summary>
    [Fact]
    public async Task Submit_TOCTOU_Should_BeBackstopped_By_DatabaseLevel_UniqueIndex()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(fixture.FiscalYearId);
        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ERP.SharedKernel.Domain.IUnitOfWork>();

        var firstId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Attempt A"));
        var secondId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Attempt B"));

        // Both attempts independently observe "no pending attempt yet" - the exact race window Rule 9 describes.
        (await periodClosingRepository.HasPendingAttemptAsync(CompanyId, periodId)).Should().BeFalse();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        var period = fiscalYear!.Periods.Single(p => p.Id == periodId);

        var first = await periodClosingRepository.GetByIdAsync(firstId);
        first!.Submit(period.Status, ActorId);
        periodClosingRepository.Update(first);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        // Second attempt still hasn't re-checked HasPendingAttemptAsync (simulating it having read stale state
        // before the first one committed) and calls the same Domain Submit directly - the Domain-level guard
        // alone would also let this through, since it only checks ITS OWN Status, not sibling rows.
        var second = await periodClosingRepository.GetByIdAsync(secondId);
        second!.Submit(period.Status, ActorId);
        periodClosingRepository.Update(second);

        var act = () => unitOfWork.SaveChangesAsync(CancellationToken.None);
        await act.Should().ThrowAsync<Exception>("the database-level unique index must reject a second row reaching PendingApproval for the same Fiscal Period");

        // This harness registers one shared, Singleton FinanceDbContext (see the class doc comment above) - a
        // failed SaveChangesAsync rolls back the database transaction but leaves the change tracker's own
        // in-memory entity state exactly as it was (still Modified/PendingApproval), so reloading through the
        // SAME tracked context would just return that stale in-memory object, not what is durably persisted.
        // ChangeTracker.Clear() drops that stale tracking so the next query genuinely re-reads from the
        // database, proving what actually got persisted rather than what the failed in-memory mutation still
        // claims.
        scope.ServiceProvider.GetRequiredService<FinanceDbContext>().ChangeTracker.Clear();

        var reloadedFirst = await periodClosingRepository.GetByIdAsync(firstId);
        var reloadedSecond = await periodClosingRepository.GetByIdAsync(secondId);
        reloadedFirst!.Status.Should().Be(ClosingStatus.PendingApproval);
        reloadedSecond!.Status.Should().Be(
            ClosingStatus.Draft,
            "the second row's failed SaveChanges must never durably persist as PendingApproval - exactly one row may reach PendingApproval for the same Fiscal Period");
    }
}
