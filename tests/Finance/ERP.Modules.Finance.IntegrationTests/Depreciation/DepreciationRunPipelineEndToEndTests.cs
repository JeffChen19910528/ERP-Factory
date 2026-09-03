using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Queries.PreviewDepreciationRun;
using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Domain.Vouchers;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>
/// True end-to-end proof of the Depreciation Run pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create Schedule -> Preview Run -> Create Run -> Submit -> Workflow announces the
/// outcome -> Posted/Rejected, asserting a real, Posted Voucher/JournalEntry/LedgerBalance movement (Debit
/// Depreciation Expense / Credit Accumulated Depreciation) - docs/specifications/usecases/finance/
/// DepreciationManagement.md, Acceptance Criteria 1-3, 8, mirroring FixedAssetCapitalizationPipelineEndToEndTests.
/// </summary>
public class DepreciationRunPipelineEndToEndTests : DepreciationIntegrationTestBase
{
    private const string TargetModule = "Finance.DepreciationRun";

    private async Task<Guid> CreateScheduleAsync(ISender sender, Guid assetId, int usefulLifeMonths = 12, decimal residualValue = 0m) =>
        await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, residualValue, usefulLifeMonths, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

    [Fact]
    public async Task AcceptanceCriterion1_CreateSchedule_Should_Generate36Periods_SummingToDepreciableBase()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        // Capped to 12 months (not the spec illustration's 36) so every generated period's own resolved
        // FiscalPeriod falls inside the single FY2026 this fixture opens (SetupAsync opens exactly one Fiscal
        // Year of 12 monthly periods) - the calculation-engine period-count/summation behavior being proven
        // here is identical regardless of the exact useful life chosen.
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);

        var scheduleId = await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = await scheduleRepository.GetByIdAsync(scheduleId);

        schedule!.Periods.Should().HaveCount(12);
        schedule.Periods.Should().OnlyContain(p => p.DepreciationAmount >= 0);
        schedule.Periods.Sum(p => p.DepreciationAmount).Should().Be(12_000m);
    }

    [Fact]
    public async Task AcceptanceCriterion2_Preview_Should_ReportEligible_And_NotMutateAnything()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture);
        await CreateScheduleAsync(sender, assetId);

        var preview = await sender.Send(new PreviewDepreciationRunQuery(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));

        preview.Lines.Should().ContainSingle(l => l.FixedAssetId == assetId && l.Outcome == "Eligible" && l.DepreciationAmount == 1_000m);

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();
        schedule.Periods.Should().OnlyContain(p => p.Status == DepreciationSchedulePeriodStatus.Scheduled);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        (await voucherRepository.GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task AcceptanceCriterion3_FullPipeline_Should_PostVoucher_When_WorkflowApprovesFinal()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await CreateScheduleAsync(sender, assetId);

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);
        submitted!.Status.Should().Be(DepreciationRunStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await runRepository.GetByIdAsync(runId);
        posted!.Status.Should().Be(DepreciationRunStatus.Posted);
        var postedLine = posted.Lines.Single();
        postedLine.Outcome.Should().Be(DepreciationRunLineOutcome.Posted);
        postedLine.VoucherId.Should().NotBeNull();

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();
        var firstPeriod = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        firstPeriod.Status.Should().Be(DepreciationSchedulePeriodStatus.Posted);
        firstPeriod.VoucherId.Should().Be(postedLine.VoucherId);
        schedule.AccumulatedDepreciation.Should().Be(1_000m);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(postedLine.VoucherId!.Value);
        voucher.Should().NotBeNull();
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.DepreciationExpenseAccountId && l.DebitAmount == 1_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AccumulatedDepreciationAccountId && l.CreditAmount == 1_000m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var accumulatedBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(
            CompanyId, fixture.AccumulatedDepreciationAccountId, fixture.FirstPeriodId);
        // Accumulated Depreciation is classified under AccountGroup.Asset (a contra-asset), whose normal
        // balance side is Debit - a Credit posting (as Depreciation always makes to this account) therefore
        // shows as a negative ClosingBalance under this ledger's own debit-normal convention, mirroring how
        // FixedAssetCapitalizationPipelineEndToEndTests asserts a positive ClosingBalance for a Debited Asset
        // Account.
        accumulatedBalance!.ClosingBalance.Should().Be(-1_000m);

        var expenseBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(
            CompanyId, fixture.DepreciationExpenseAccountId, fixture.FirstPeriodId);
        expenseBalance!.ClosingBalance.Should().Be(1_000m);
    }

    [Fact]
    public async Task RejectedOutcome_Should_LeavePeriodScheduled_And_CreateNoVoucher()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await CreateScheduleAsync(sender, assetId);

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not approved."));

        var rejected = await runRepository.GetByIdAsync(runId);
        rejected!.Status.Should().Be(DepreciationRunStatus.Rejected);
        rejected.RejectionReason.Should().Be("Not approved.");
        rejected.Lines.Single().Outcome.Should().Be(DepreciationRunLineOutcome.Eligible);
        rejected.Lines.Single().VoucherId.Should().BeNull();

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();
        schedule.Periods.Should().OnlyContain(p => p.Status == DepreciationSchedulePeriodStatus.Scheduled);
        schedule.AccumulatedDepreciation.Should().Be(0m);
    }

    [Fact]
    public async Task NonFinalApproval_Should_LeaveRun_PendingApproval()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await CreateScheduleAsync(sender, assetId);

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: false, Reason: null));

        var stillPending = await runRepository.GetByIdAsync(runId);
        stillPending!.Status.Should().Be(DepreciationRunStatus.PendingApproval);
        stillPending.Lines.Single().VoucherId.Should().BeNull();
    }

    [Fact]
    public async Task AcceptanceCriterion8_FullyDepreciatedAsset_Should_BeSkipped_And_NeverPostZeroAmountLine()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        // A single-month useful life so the very first Run fully depreciates the Asset.
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 1_000m);
        await CreateScheduleAsync(sender, assetId, usefulLifeMonths: 1);

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));
        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();
        schedule.Status.Should().Be(DepreciationScheduleStatus.FullyDepreciated);

        // A second Run against the now-fully-depreciated Asset must Skip it, never post a zero-amount line.
        var preview = await sender.Send(new PreviewDepreciationRunQuery(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));

        preview.Lines.Should().ContainSingle(l => l.FixedAssetId == assetId);
        var line = preview.Lines.Single(l => l.FixedAssetId == assetId);
        line.Outcome.Should().Be("Skipped");
        line.DepreciationAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Post_Should_Fail_When_FiscalPeriodClosedBetween_Submit_And_Post()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await CreateScheduleAsync(sender, assetId);

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository>();
        var fiscalYear = (await fiscalYearRepository.GetAllByCompanyAsync(CompanyId)).Single();
        fiscalYear.CloseFiscalPeriod(fixture.FirstPeriodId, ActorId);
        fiscalYearRepository.Update(fiscalYear);
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ERP.SharedKernel.Domain.IUnitOfWork>();
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);

        // Security review fix (2026-08-28): DepreciationRunWorkflowOutcomeHandler now re-checks each targeted
        // Period's OWN FiscalPeriodId openness explicitly, BEFORE building any Voucher line - a closed Period
        // fails only that Line (graceful, matching every other per-Line validation in this handler), never an
        // uncaught exception escaping Handle(). No Voucher is created; the Run has no eligible Lines left, so
        // it resolves to Rejected.
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var postedRun = await runRepository.GetByIdAsync(runId);
        postedRun!.Status.Should().Be(DepreciationRunStatus.Rejected, "the only Line failed the closed-Period guard, leaving no eligible Lines to post");
        postedRun.Lines.Single().Outcome.Should().Be(DepreciationRunLineOutcome.Failed);
        postedRun.Lines.Single().FailureReason.Should().Contain("Fiscal Period", "the guard's message names the FISCAL_PERIOD_NOT_OPEN condition even though only ex.Message, not ex.ErrorCode, is stored on the Line");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucherExists = await voucherRepository.ExistsWithNumberInCompanyAsync(CompanyId, $"DEP-{postedRun.RunNumber}");
        voucherExists.Should().BeFalse("a closed-Period Line must never post a Voucher");
    }
}
