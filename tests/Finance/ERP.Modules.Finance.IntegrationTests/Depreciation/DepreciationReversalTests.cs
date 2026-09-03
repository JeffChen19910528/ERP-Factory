using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;
using ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;
using ERP.Modules.Finance.Application.Depreciation.Commands.ReverseDepreciationPeriod;
using ERP.Modules.Finance.Application.Depreciation.Commands.SubmitDepreciationRun;
using ERP.Modules.Finance.Domain.Depreciation;
using ERP.Modules.Finance.Domain.Vouchers;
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
/// Proves Acceptance Criterion 5 (docs/specifications/usecases/finance/DepreciationManagement.md): reversing a
/// Posted Period creates a real Voucher reversal through ReverseVoucherCommand, the Period becomes Reversed,
/// and the Schedule's own computed AccumulatedDepreciation drops immediately.
/// </summary>
public class DepreciationReversalTests : DepreciationIntegrationTestBase
{
    private const string TargetModule = "Finance.DepreciationRun";

    private async Task<(Guid AssetId, Guid ScheduleId, Guid PeriodId, Guid VoucherId)> CreatePostedPeriodAsync(
        IServiceProvider services, ISender sender, IPublisher publisher, DepreciationFixture fixture)
    {
        var assetRepository = services.GetRequiredService<IFixedAssetRepository>();
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 12_000m);
        await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 12, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

        var runId = await sender.Send(new CreateDepreciationRunCommand(
            fixture.FirstPeriodId, PostingDate, DepreciationRunScopeType.AllEligibleAssets, null, [], null));
        await sender.Send(new SubmitDepreciationRunCommand(runId));

        var runRepository = services.GetRequiredService<IDepreciationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var scheduleRepository = services.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = (await scheduleRepository.GetAllByFixedAssetIdAsync(assetId)).Single();
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();

        return (assetId, schedule.Id, period.Id, period.VoucherId!.Value);
    }

    [Fact]
    public async Task Reverse_Should_CreateRealVoucherReversal_And_MarkPeriodReversed_And_DropAccumulatedDepreciation()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);
        var (_, scheduleId, periodId, originalVoucherId) = await CreatePostedPeriodAsync(scope.ServiceProvider, sender, publisher, fixture);

        await sender.Send(new ReverseDepreciationPeriodCommand(scheduleId, periodId, PostingDate));

        var scheduleRepository = scope.ServiceProvider.GetRequiredService<IDepreciationScheduleRepository>();
        var schedule = await scheduleRepository.GetByIdAsync(scheduleId);
        var period = schedule!.Periods.Single(p => p.Id == periodId);
        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Reversed);
        schedule.AccumulatedDepreciation.Should().Be(0m, "the reversed Period no longer counts toward AccumulatedDepreciation");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var originalVoucher = await voucherRepository.GetByIdAsync(originalVoucherId);
        originalVoucher!.Status.Should().Be(VoucherStatus.Reversed);

        // A real reversing Voucher exists (Voucher.CreateReversal's own "REV-{VoucherNumber}" naming convention,
        // mirrors VoucherPipelineEndToEndTests' own Reverse assertions), not merely a silent status flip with
        // no accounting consequence.
        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var reversalVoucher = await dbContext.Vouchers
            .Include(v => v.Lines)
            .FirstOrDefaultAsync(v => v.CompanyId == CompanyId && v.VoucherNumber == $"REV-{originalVoucher.VoucherNumber}");
        reversalVoucher.Should().NotBeNull();
        reversalVoucher!.Status.Should().Be(VoucherStatus.Posted);
        reversalVoucher.Lines.Should().Contain(l => l.AccountId == fixture.AccumulatedDepreciationAccountId && l.DebitAmount == 1_000m);
        reversalVoucher.Lines.Should().Contain(l => l.AccountId == fixture.DepreciationExpenseAccountId && l.CreditAmount == 1_000m);
    }

    [Fact]
    public async Task Reverse_Should_Throw_When_PeriodNeverPosted()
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
        var schedule = await scheduleRepository.GetByIdAsync(scheduleId);
        var unpostedPeriodId = schedule!.Periods.First().Id;

        var act = () => sender.Send(new ReverseDepreciationPeriodCommand(scheduleId, unpostedPeriodId, PostingDate));

        await act.Should().ThrowAsync<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>()
            .Where(e => e.ErrorCode == "DEPRECIATION_PERIOD_POSTED_IMMUTABLE");
    }

    [Fact]
    public async Task Reverse_Should_RevertScheduleStatus_FromFullyDepreciatedToActive()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var fixture = await SetupAsync(sender);
        var assetId = await CreateCapitalizedAssetAsync(sender, publisher, assetRepository, fixture, 1_000m);
        await sender.Send(new CreateDepreciationScheduleCommand(
            assetId, DepreciationMethod.StraightLine, 0m, 1, null, null, AcquisitionDate, DepreciationFrequency.Monthly));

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
        var period = schedule.Periods.Single();

        await sender.Send(new ReverseDepreciationPeriodCommand(schedule.Id, period.Id, PostingDate));

        var reloaded = await scheduleRepository.GetByIdAsync(schedule.Id);
        reloaded!.Status.Should().Be(DepreciationScheduleStatus.Active);
    }
}
