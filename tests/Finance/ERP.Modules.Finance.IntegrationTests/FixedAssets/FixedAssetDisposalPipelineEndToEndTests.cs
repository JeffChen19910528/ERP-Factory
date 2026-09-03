using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetDisposal;
using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Domain.Vouchers;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

/// <summary>
/// True end-to-end proof of the Fixed Asset Disposal/Retirement pipeline against a real MediatR container and
/// real SQLite-backed repositories: Create -> Acquire -> Capitalize -> SubmitForDisposal -> Workflow announces
/// the outcome -> Disposed/Retired/InService, asserting a real, Posted Voucher removing the full
/// CapitalizedCost from the Asset Account and recording Gain/Loss correctly for proceeds above/below/equal to
/// cost (docs/specifications/usecases/finance/FixedAssetManagement.md, Acceptance Criteria 5-6).
/// </summary>
public class FixedAssetDisposalPipelineEndToEndTests : FixedAssetIntegrationTestBase
{
    private const string CapitalizationTargetModule = "Finance.FixedAssetCapitalization";
    private const string DisposalTargetModule = "Finance.FixedAssetDisposal";
    private static readonly DateOnly AcquisitionDate = new(2026, 1, 15);
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private async Task<(Guid AssetId, FixedAssetFixture Fixture)> CreateInServiceAssetAsync(
        ISender sender, IPublisher publisher, IFixedAssetRepository assetRepository, decimal acquisitionCost = 10_000m)
    {
        var fixture = await SetupAsync(sender);

        var assetId = await sender.Send(new CreateFixedAssetCommand("Forklift", fixture.AssetCategoryId, null, "Warehouse A", null, "John Doe", null));
        await sender.Send(new AcquireFixedAssetCommand(assetId, AcquisitionDate, acquisitionCost, null, null, CurrencyId));
        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, CapitalizationTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        return (assetId, fixture);
    }

    [Fact]
    public async Task Sale_Should_PostGain_When_ProceedsExceedCost()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (assetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold above book value", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var disposed = await assetRepository.GetByIdAsync(assetId);
        disposed!.Status.Should().Be(FixedAssetStatus.Disposed);
        disposed.DisposalProceeds.Should().Be(12_000m);
        disposed.DisposalVoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(disposed.DisposalVoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.DebitAmount == 12_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.GainLossAccountId && l.CreditAmount == 2_000m);
    }

    [Fact]
    public async Task Sale_Should_PostLoss_When_ProceedsBelowCost()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (assetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 6_000m, "Sold below book value", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var disposed = await assetRepository.GetByIdAsync(assetId);
        disposed!.Status.Should().Be(FixedAssetStatus.Disposed);
        disposed.DisposalProceeds.Should().Be(6_000m);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(disposed.DisposalVoucherId!.Value);
        voucher!.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.DebitAmount == 6_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.GainLossAccountId && l.DebitAmount == 4_000m);
    }

    [Fact]
    public async Task Sale_Should_PostNoGainLossLine_When_ProceedsEqualCost()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (assetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 10_000m, "Sold at book value", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var disposed = await assetRepository.GetByIdAsync(assetId);
        disposed!.Status.Should().Be(FixedAssetStatus.Disposed);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(disposed.DisposalVoucherId!.Value);
        voucher!.Lines.Should().HaveCount(2, "no Gain/Loss line is posted when proceeds equal Capitalized Cost");
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.DebitAmount == 10_000m);
        voucher.Lines.Should().NotContain(l => l.AccountId == fixture.GainLossAccountId);
    }

    [Fact]
    public async Task Retirement_Should_TransitionToRetired_With_ZeroProceeds_And_FullCostAsLoss()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (assetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Retirement, 0m, "Scrapped", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var retired = await assetRepository.GetByIdAsync(assetId);
        retired!.Status.Should().Be(FixedAssetStatus.Retired);
        retired.DisposalProceeds.Should().Be(0m);
        retired.RetirementReason.Should().Be("Scrapped");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(retired.DisposalVoucherId!.Value);
        voucher!.Lines.Should().HaveCount(2, "no proceeds line is posted when Disposal Proceeds are zero");
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.CreditAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.GainLossAccountId && l.DebitAmount == 10_000m);
    }

    [Fact]
    public async Task SaleWithZeroProceeds_And_Retirement_Should_PostIdentically()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (saleAssetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 5_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            saleAssetId, DisposalKind.Sale, 0m, "Worthless but sold", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));
        var submittedSale = await assetRepository.GetByIdAsync(saleAssetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedSale!.WorkflowInstanceId!.Value, DisposalTargetModule, saleAssetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));
        var sold = await assetRepository.GetByIdAsync(saleAssetId);

        // Reuses the same fixture (Account/FiscalPeriod/AssetCategory) rather than calling SetupAsync a second
        // time - SetupAsync creates fixed-code Accounts ("1500"/"1000"/"7000"), so a second call within the
        // same test/Company would fail with a duplicate Account Code.
        var retireAssetId = await sender.Send(new CreateFixedAssetCommand("Forklift", fixture.AssetCategoryId, null, "Warehouse A", null, "John Doe", null));
        await sender.Send(new AcquireFixedAssetCommand(retireAssetId, AcquisitionDate, 5_000m, null, null, CurrencyId));
        await sender.Send(new SubmitFixedAssetCapitalizationCommand(retireAssetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));
        var submittedCapitalization = await assetRepository.GetByIdAsync(retireAssetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedCapitalization!.WorkflowInstanceId!.Value, CapitalizationTargetModule, retireAssetId.ToString(), IsApproved: true, IsFinal: true,
            Reason: null));

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            retireAssetId, DisposalKind.Retirement, 0m, "Scrapped", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId,
            fixture.GainLossAccountId));
        var submittedRetire = await assetRepository.GetByIdAsync(retireAssetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedRetire!.WorkflowInstanceId!.Value, DisposalTargetModule, retireAssetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));
        var retired = await assetRepository.GetByIdAsync(retireAssetId);

        sold!.Status.Should().Be(FixedAssetStatus.Disposed);
        retired!.Status.Should().Be(FixedAssetStatus.Retired);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var saleVoucher = await voucherRepository.GetByIdAsync(sold.DisposalVoucherId!.Value);
        var retireVoucher = await voucherRepository.GetByIdAsync(retired.DisposalVoucherId!.Value);

        saleVoucher!.Lines.Select(l => (l.AccountId, l.DebitAmount, l.CreditAmount)).Should().BeEquivalentTo(
            retireVoucher!.Lines.Select(l => (l.AccountId, l.DebitAmount, l.CreditAmount)));
    }

    [Fact]
    public async Task Disposal_Should_ReturnToInService_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var (assetId, fixture) = await CreateInServiceAssetAsync(sender, publisher, assetRepository, 10_000m);

        await sender.Send(new SubmitFixedAssetDisposalCommand(
            assetId, DisposalKind.Sale, 12_000m, "Sold", fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId, fixture.GainLossAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        var voucherIdBeforeReject = submitted!.DisposalVoucherId;

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, DisposalTargetModule, assetId.ToString(), IsApproved: false, IsFinal: true,
            Reason: "Board declined."));

        var rejected = await assetRepository.GetByIdAsync(assetId);
        rejected!.Status.Should().Be(FixedAssetStatus.InService);
        rejected.DisposalVoucherId.Should().Be(voucherIdBeforeReject);
        rejected.DisposalVoucherId.Should().BeNull();
        rejected.WorkflowInstanceId.Should().BeNull();

        // The Asset is confirmed still mutable after a Rejected Disposal outcome (returns to InService, not terminal).
        var transferAct = () => sender.Send(new ERP.Modules.Finance.Application.FixedAssets.Commands.TransferFixedAsset.TransferFixedAssetCommand(
            assetId, "Warehouse B", null, "Jane Doe", "post-rejection move"));
        await transferAct.Should().NotThrowAsync();
    }
}
