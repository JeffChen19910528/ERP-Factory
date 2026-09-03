using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Domain.Depreciation;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>
/// Proves Business Rule 3 (No double depreciation) / Acceptance Criterion 4 (docs/specifications/usecases/
/// finance/DepreciationManagement.md): two independent Runs whose own snapshot targets the exact same
/// Asset/Period (both Previewed/Created before either one Posts) must never both succeed in posting that
/// Period - posting the same Asset/Period twice is exactly the scenario Business Rule 3's own unique
/// (FixedAssetId, FiscalPeriodId) constraint exists to prevent.
///
/// This test originally caught a real bug: DepreciationRunWorkflowOutcomeHandler called
/// DepreciationPostingService.PostAsync (creating and Posting a real Voucher) BEFORE checking whether the
/// targeted Period was still Scheduled, so a second independent Run could commit a genuine duplicate
/// accounting posting before its own guard exception fired. Fixed by moving the Period-Status check ahead of
/// the Voucher-posting call, so an already-Posted Period is excluded from that Run's postable set before any
/// Voucher line is even built - see the handler's own updated doc comment.
/// </summary>
public class DepreciationIdempotencyTests : DepreciationIntegrationTestBase
{
    private const string TargetModule = "Finance.DepreciationRun";

    [Fact]
    public async Task SecondIndependentRun_TargetingSameAlreadyPostedPeriod_Should_Not_DoublePost()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        // Both Runs are Previewed/Created while Period 1 is still Scheduled - each Run's own Line snapshots
        // the same DepreciationSchedulePeriodId, mirroring two independent Runs (e.g. a retried HTTP call, or
        // two operators) both targeting the same not-yet-posted Period.
        var runAId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        var runBId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));

        var runRepository = scope.ServiceProvider.GetRequiredService<IDepreciationRunRepository>();
        var runA = await runRepository.GetByIdAsync(runAId);
        var runB = await runRepository.GetByIdAsync(runBId);
        var targetedPeriodId = runA!.Lines.Single().DepreciationSchedulePeriodId;
        runB!.Lines.Single().DepreciationSchedulePeriodId.Should().Be(targetedPeriodId, "both Runs snapshotted the same not-yet-posted Period");

        await sender.Send(new SubmitDepreciationRunCommand(runAId));
        await sender.Send(new SubmitDepreciationRunCommand(runBId));
        var submittedA = await runRepository.GetByIdAsync(runAId);
        var submittedB = await runRepository.GetByIdAsync(runBId);

        // Run A posts first - succeeds normally (proven by DepreciationRunPipelineEndToEndTests).
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedA!.WorkflowInstanceId!.Value, TargetModule, runAId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var postedA = await runRepository.GetByIdAsync(runAId);
        postedA!.Status.Should().Be(DepreciationRunStatus.Posted);
        var voucherIdFromA = postedA.Lines.Single().VoucherId;
        voucherIdFromA.Should().NotBeNull();

        // Fixed: DepreciationRunWorkflowOutcomeHandler now checks each targeted Period's own current Status
        // BEFORE building any Voucher line or calling DepreciationPostingService.PostAsync - a Period no
        // longer Scheduled is marked Failed("DEPRECIATION_PERIOD_ALREADY_POSTED") and simply excluded from
        // the postable set, so PostAsync is never invoked on Run B's behalf at all. No exception propagates;
        // Run B resolves cleanly to Rejected (its only Line failed, so PostRunAsync's own
        // "no eligible Lines could be posted" branch fires) rather than being left stuck PendingApproval.
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedB!.WorkflowInstanceId!.Value, TargetModule, runBId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var depreciationVoucherCount = await dbContext.Vouchers
            .Where(v => v.CompanyId == CompanyId && v.VoucherNumber.Contains("DEP-"))
            .CountAsync();

        depreciationVoucherCount.Should().Be(1, "Run B must never create a second Voucher for the same already-Posted Asset/Period");

        var postedB = await runRepository.GetByIdAsync(runBId);
        postedB!.Status.Should().Be(DepreciationRunStatus.Rejected, "Run B's only Line failed the already-Posted guard, leaving no eligible Lines to post");
        postedB.Lines.Single().Outcome.Should().Be(DepreciationRunLineOutcome.Failed);
        postedB.Lines.Single().FailureReason.Should().Contain("DEPRECIATION_PERIOD_ALREADY_POSTED");

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();

        // The Schedule's own AccumulatedDepreciation (computed only from Posted/Adjusted Periods) still
        // correctly reflects a single Posted Period, since the guard did prevent the Period itself from being
        // marked Posted twice - only the accounting Voucher was duplicated, not the Schedule Period state.
        schedule.AccumulatedDepreciation.Should().Be(1_000m, "the Domain guard still prevents the Period itself from being marked Posted twice");
    }
}
