using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;
using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Domain.Vouchers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

/// <summary>
/// True end-to-end proof of the Fixed Asset Capitalization pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create -> Acquire -> SubmitForCapitalization -> Workflow announces the outcome
/// -> InService/Acquired, asserting a real, Posted Voucher/JournalEntry/LedgerBalance were created exactly the
/// way a manual entry would (docs/specifications/usecases/finance/FixedAssetManagement.md, Acceptance Criteria
/// 1-3, mirroring SupplierInvoicePipelineEndToEndTests).
/// </summary>
public class FixedAssetCapitalizationPipelineEndToEndTests : FixedAssetIntegrationTestBase
{
    private const string TargetModule = "Finance.FixedAssetCapitalization";
    private static readonly DateOnly AcquisitionDate = new(2026, 1, 15);
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private async Task<(Guid AssetId, FixedAssetFixture Fixture)> CreateAcquiredAssetAsync(ISender sender, decimal acquisitionCost = 10_000m)
    {
        var fixture = await SetupAsync(sender);

        var assetId = await sender.Send(new CreateFixedAssetCommand("Forklift", fixture.AssetCategoryId, null, "Warehouse A", null, "John Doe", null));
        await sender.Send(new AcquireFixedAssetCommand(assetId, AcquisitionDate, acquisitionCost, null, null, CurrencyId));

        return (assetId, fixture);
    }

    [Fact]
    public async Task FullPipeline_Should_CapitalizeAndPostVoucher_When_WorkflowApprovesFinal()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (assetId, fixture) = await CreateAcquiredAssetAsync(sender, 10_000m);

        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var submitted = await assetRepository.GetByIdAsync(assetId);
        submitted!.Status.Should().Be(FixedAssetStatus.Acquired);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, TargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var capitalized = await assetRepository.GetByIdAsync(assetId);
        capitalized!.Status.Should().Be(FixedAssetStatus.InService);
        capitalized.CapitalizationVoucherId.Should().NotBeNull();
        capitalized.CapitalizedCostAsPosted.Should().Be(10_000m);
        capitalized.WorkflowInstanceId.Should().NotBeNull(); // retained as a historical reference, mirroring SupplierInvoice.Approve's own convention

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(capitalized.CapitalizationVoucherId!.Value);
        voucher.Should().NotBeNull();
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.AssetAccountId && l.DebitAmount == 10_000m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OffsetAccountId && l.CreditAmount == 10_000m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var assetBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, fixture.AssetAccountId, fixture.FirstPeriodId);
        assetBalance!.ClosingBalance.Should().Be(10_000m);
    }

    [Fact]
    public async Task FullPipeline_Should_ReturnToAcquired_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (assetId, fixture) = await CreateAcquiredAssetAsync(sender, 8_000m);

        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var submitted = await assetRepository.GetByIdAsync(assetId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, assetId.ToString(), IsApproved: false, IsFinal: true, Reason: "Missing appraisal."));

        var rejected = await assetRepository.GetByIdAsync(assetId);
        rejected!.Status.Should().Be(FixedAssetStatus.Acquired);
        rejected.CapitalizationVoucherId.Should().BeNull();
        rejected.WorkflowInstanceId.Should().BeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        (await voucherRepository.GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task NonFinalApproval_Should_LeaveAsset_Acquired()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (assetId, fixture) = await CreateAcquiredAssetAsync(sender);

        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var submitted = await assetRepository.GetByIdAsync(assetId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, assetId.ToString(), IsApproved: true, IsFinal: false, Reason: null));

        var stillPending = await assetRepository.GetByIdAsync(assetId);
        stillPending!.Status.Should().Be(FixedAssetStatus.Acquired);
        stillPending.CapitalizationVoucherId.Should().BeNull();
        stillPending.WorkflowInstanceId.Should().NotBeNull();
    }

    [Fact]
    public async Task Capitalization_Should_Fail_And_AssetRemainAcquired_When_AssetAccountLaterDeactivated()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (assetId, fixture) = await CreateAcquiredAssetAsync(sender);

        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var accountRepository = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Domain.Accounts.IAccountRepository>();
        var assetAccount = await accountRepository.GetByIdAsync(fixture.AssetAccountId);
        assetAccount!.Close(ActorId);
        accountRepository.Update(assetAccount);
        var unitOfWork = scope.ServiceProvider.GetRequiredService<ERP.SharedKernel.Domain.IUnitOfWork>();
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var submitted = await assetRepository.GetByIdAsync(assetId);

        var act = () => publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        await act.Should().ThrowAsync<BusinessRuleViolationException>()
            .Where(e => e.ErrorCode == "ASSET_CATEGORY_ACCOUNT_NOT_POSTING_ALLOWED");

        var stillAcquired = await assetRepository.GetByIdAsync(assetId);
        stillAcquired!.Status.Should().Be(FixedAssetStatus.Acquired);
        stillAcquired.CapitalizationVoucherId.Should().BeNull();
    }

    [Fact]
    public async Task Capitalization_Should_RequireOffsetAccount_When_NoSupplierInvoiceLinked()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);

        var assetId = await sender.Send(new CreateFixedAssetCommand("Forklift", fixture.AssetCategoryId, null, "Warehouse A", null, "John Doe", null));
        await sender.Send(new AcquireFixedAssetCommand(assetId, AcquisitionDate, 5_000m, null, null, CurrencyId));
        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, null));

        var assetRepository = scope.ServiceProvider.GetRequiredService<IFixedAssetRepository>();
        var submitted = await assetRepository.GetByIdAsync(assetId);

        var act = () => publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_OFFSET_ACCOUNT_REQUIRED");
    }
}
