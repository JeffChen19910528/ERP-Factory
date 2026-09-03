using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetDisposal;
using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Domain.Vouchers;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>
/// Extends (does not replace) FixedAssetDisposalPipelineEndToEndTests' own Gain/Loss assertions - proves
/// Acceptance Criterion 6 (docs/specifications/usecases/finance/DepreciationManagement.md, Integration
/// Points): a Disposal with Posted Accumulated Depreciation nets book value correctly and posts a third
/// Voucher line removing it, an Asset with no Depreciation Schedule at all is fully backward compatible with
/// pre-Depreciation-sprint behavior, and Disposing/Retiring an Asset with an Active Schedule leaves it
/// Suspended (DepreciationScheduleSuspensionService wiring).
/// </summary>
public class FixedAssetDisposalDepreciationIntegrationTests : DepreciationIntegrationTestBase
{
    private const string DepreciationRunTargetModule = "Finance.DepreciationRun";
    private const string DisposalTargetModule = "Finance.FixedAssetDisposal";

    private async Task<Guid> PostOneDepreciationPeriodAsync(IServiceProvider services, ISender sender, IPublisher publisher, Guid assetId, DepreciationFixture fixture)
    {
        await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var runRepository = services.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DepreciationRunTargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        return runId;
    }

    [Fact]
    public async Task AcceptanceCriterion6_Dispose_Should_NetBookValueAgainstAccumulatedDepreciation_And_PostThirdVoucherLine()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);

        // Post one Period (1,000) of Accumulated Depreciation before Disposal.
        await PostOneDepreciationPeriodAsync(scope.ServiceProvider, sender, publisher, assetId, fixture);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId, fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var disposed = await assetRepository.GetByIdAsync(assetId);
        disposed!.Status.Should().Be(FixedAssetStatus.Disposed);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(disposed.DisposalVoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);

        // Credit the Asset Account for the full CapitalizedCost (12,000).
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 12_000m);

        // Third line: Debit Accumulated Depreciation Account for exactly the Posted amount (1,000), removing
        // it from the books alongside the Asset Account.
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AccumulatedDepreciationAccountId && l.DebitAmount == 1_000m);

        // Net book value = 12,000 - 1,000 = 11,000; proceeds = 12,000; Gain = 1,000 (not 0, which the pre-
        // Depreciation-sprint full-cost calculation would have produced).
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.GainLossAccountId && l.CreditAmount == 1_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.DebitAmount == 12_000m);
        voucher.Lines.Should().HaveCount(4);
    }

    [Fact]
    public async Task Dispose_Should_ProduceByteIdenticalVoucherLines_When_NoDepreciationScheduleExists_FullBackwardCompatibility()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        // No Depreciation Schedule is ever created for this Asset - the exact pre-Depreciation-sprint scenario.
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold above book value", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var disposed = await assetRepository.GetByIdAsync(assetId);
        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(disposed!.DisposalVoucherId!.Value);

        // Identical shape to FixedAssetDisposalPipelineEndToEndTests.Sale_Should_PostGain_When_ProceedsExceedCost:
        // exactly 3 lines (Asset Account credit, Offset Account debit, Gain/Loss credit) - no 4th Accumulated
        // Depreciation line is ever added when AccumulatedDepreciation resolves to 0.
        voucher!.Lines.Should().HaveCount(3);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.DebitAmount == 12_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.GainLossAccountId && l.CreditAmount == 2_000m);
        voucher.Lines.Should().NotContain(l => l.AccountId == fixture.AccumulatedDepreciationAccountId);
    }

    [Fact]
    public async Task Dispose_Should_LeaveActiveDepreciationSchedule_Suspended()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        var scheduleId = await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        (await scheduleRepository.GetByIdAsync(scheduleId))!.Status.Should().Be(DepreciationScheduleStatus.Active);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId, fixture.GainLossAccountId));
        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var reloadedSchedule = await scheduleRepository.GetByIdAsync(scheduleId);
        reloadedSchedule!.Status.Should().Be(DepreciationScheduleStatus.Suspended);
    }

    [Fact]
    public async Task Retire_Should_LeaveActiveDepreciationSchedule_Suspended()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        var scheduleId = await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Retirement, 0m, "Scrapped", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId, fixture.GainLossAccountId));
        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var retired = await assetRepository.GetByIdAsync(assetId);
        retired!.Status.Should().Be(FixedAssetStatus.Retired);

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var reloadedSchedule = await scheduleRepository.GetByIdAsync(scheduleId);
        reloadedSchedule!.Status.Should().Be(DepreciationScheduleStatus.Suspended);
    }

    [Fact]
    public async Task Dispose_Should_NotThrow_When_NoDepreciationScheduleExists_SuspensionServiceNoOps()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId, fixture.GainLossAccountId));
        var submitted = await assetRepository.GetByIdAsync(assetId);

        var act = () => publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        await act.Should().NotThrowAsync();

        var disposed = await assetRepository.GetByIdAsync(assetId);
        disposed!.Status.Should().Be(FixedAssetStatus.Disposed);
    }
}
