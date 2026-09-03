using ERP.Modules.Finance.Domain.FixedAssets;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.FixedAssets;

public class FixedAssetTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid SupplierInvoiceId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid OffsetAccountId = Guid.NewGuid();
    private static readonly Guid GainLossAccountId = Guid.NewGuid();
    private static readonly DateOnly AcquisitionDate = new(2026, 1, 15);
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private static FixedAsset CreateDraft(string assetNumber = "FA-2026-0001") =>
        FixedAsset.Create(
            TenantId, CompanyId, assetNumber, "Forklift", AssetCategoryId, null, "Warehouse A", null, "John Doe", null, ActorId);

    private static FixedAsset CreateAcquired(decimal acquisitionCost = 10_000m)
    {
        var asset = CreateDraft();
        asset.Acquire(AcquisitionDate, acquisitionCost, SupplierId, SupplierInvoiceId, CurrencyId, ActorId);
        return asset;
    }

    private static FixedAsset CreateInService(decimal acquisitionCost = 10_000m)
    {
        var asset = CreateAcquired(acquisitionCost);
        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);
        asset.Capitalize(Guid.NewGuid(), ActorId);
        return asset;
    }

    private static FixedAsset CreateDisposed(decimal acquisitionCost = 10_000m)
    {
        var asset = CreateInService(acquisitionCost);
        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "Sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);
        asset.Dispose(Guid.NewGuid(), ActorId);
        return asset;
    }

    private static FixedAsset CreateRetired(decimal acquisitionCost = 10_000m)
    {
        var asset = CreateInService(acquisitionCost);
        asset.SubmitForDisposal(DisposalKind.Retirement, 0m, "Scrapped", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);
        asset.Retire(Guid.NewGuid(), ActorId);
        return asset;
    }

    // ---------- Create ----------

    [Fact]
    public void Create_Should_Throw_When_AssetNumberMissing()
    {
        var act = () => FixedAsset.Create(TenantId, CompanyId, " ", "Forklift", AssetCategoryId, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AssetNameMissing()
    {
        var act = () => FixedAsset.Create(TenantId, CompanyId, "FA-2026-0001", " ", AssetCategoryId, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_NAME_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AssetCategoryIdEmpty()
    {
        var act = () => FixedAsset.Create(TenantId, CompanyId, "FA-2026-0001", "Forklift", Guid.Empty, null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_CATEGORY_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_With_DraftStatus()
    {
        var asset = CreateDraft();

        asset.Status.Should().Be(FixedAssetStatus.Draft);
        asset.AcquisitionCost.Should().Be(0);
        asset.CapitalizedCost.Should().Be(0);
        asset.StatusHistory.Should().BeEmpty();
    }

    // ---------- Update ----------

    [Fact]
    public void Update_Should_Throw_When_AssetNameMissing()
    {
        var asset = CreateDraft();

        var act = () => asset.Update(" ", null, null, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_NAME_REQUIRED");
    }

    [Fact]
    public void Update_Should_Succeed_While_Draft()
    {
        var asset = CreateDraft();

        asset.Update("Forklift Renamed", null, "Warehouse B", null, "Jane Doe", "note", ActorId);

        asset.AssetName.Should().Be("Forklift Renamed");
        asset.LocationDescription.Should().Be("Warehouse B");
        asset.CustodianName.Should().Be("Jane Doe");
    }

    [Fact]
    public void Update_Should_Succeed_While_Acquired()
    {
        var asset = CreateAcquired();

        asset.Update("Forklift Renamed", null, "Warehouse B", null, "Jane Doe", "note", ActorId);

        asset.AssetName.Should().Be("Forklift Renamed");
    }

    [Fact]
    public void Update_Should_Throw_When_InService()
    {
        var asset = CreateInService();

        var act = () => asset.Update("Forklift Renamed", null, "Warehouse B", null, "Jane Doe", "note", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    // ---------- Acquire ----------

    [Fact]
    public void Acquire_Should_Throw_When_NotDraft()
    {
        var asset = CreateAcquired();

        var act = () => asset.Acquire(AcquisitionDate, 5_000m, SupplierId, SupplierInvoiceId, CurrencyId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Acquire_Should_Throw_When_AcquisitionCostNotPositive(decimal cost)
    {
        var asset = CreateDraft();

        var act = () => asset.Acquire(AcquisitionDate, cost, SupplierId, SupplierInvoiceId, CurrencyId, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_ACQUISITION_COST_INVALID");
    }

    [Fact]
    public void Acquire_Should_Throw_When_CurrencyIdEmpty()
    {
        var asset = CreateDraft();

        var act = () => asset.Acquire(AcquisitionDate, 10_000m, SupplierId, SupplierInvoiceId, Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_CURRENCY_REQUIRED");
    }

    [Fact]
    public void Acquire_Should_Succeed_And_AppendStatusHistory()
    {
        var asset = CreateAcquired(10_000m);

        asset.Status.Should().Be(FixedAssetStatus.Acquired);
        asset.AcquisitionCost.Should().Be(10_000m);
        asset.CapitalizedCost.Should().Be(10_000m);
        asset.StatusHistory.Should().ContainSingle(h => h.FromStatus == FixedAssetStatus.Draft && h.ToStatus == FixedAssetStatus.Acquired);
    }

    // ---------- AddAdditionalCost ----------

    [Fact]
    public void AddAdditionalCost_Should_Throw_When_Draft()
    {
        var asset = CreateDraft();

        var act = () => asset.AddAdditionalCost(100m, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddAdditionalCost_Should_Throw_When_AmountNotPositive(decimal amount)
    {
        var asset = CreateAcquired();

        var act = () => asset.AddAdditionalCost(amount, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_ADDITIONAL_COST_INVALID");
    }

    [Fact]
    public void AddAdditionalCost_Should_Succeed_While_Acquired_And_Accumulate()
    {
        var asset = CreateAcquired(10_000m);

        asset.AddAdditionalCost(500m, ActorId);
        asset.AddAdditionalCost(250m, ActorId);

        asset.AdditionalCost.Should().Be(750m);
        asset.CapitalizedCost.Should().Be(10_750m);
    }

    [Fact]
    public void AddAdditionalCost_Should_Succeed_While_InService_But_NotChangeCapitalizedCostAsPosted()
    {
        var asset = CreateInService(10_000m);
        var postedBefore = asset.CapitalizedCostAsPosted;

        asset.AddAdditionalCost(1_000m, ActorId);

        asset.AdditionalCost.Should().Be(1_000m);
        asset.CapitalizedCost.Should().Be(11_000m);
        asset.CapitalizedCostAsPosted.Should().Be(postedBefore);
        asset.CapitalizedCostAsPosted.Should().Be(10_000m);
    }

    // ---------- SubmitForCapitalization ----------

    [Fact]
    public void SubmitForCapitalization_Should_Throw_When_NotAcquired()
    {
        var asset = CreateDraft();

        var act = () => asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void SubmitForCapitalization_Should_StagePendingFields()
    {
        var asset = CreateAcquired();

        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);

        asset.PendingFiscalPeriodId.Should().Be(FiscalPeriodId);
        asset.PendingPostingDate.Should().Be(PostingDate);
        asset.PendingOffsetAccountId.Should().Be(OffsetAccountId);
        asset.Status.Should().Be(FixedAssetStatus.Acquired);
    }

    // ---------- AttachWorkflowInstance ----------

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_Empty()
    {
        var asset = CreateAcquired();

        var act = () => asset.AttachWorkflowInstance(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_WORKFLOW_INSTANCE_REQUIRED");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_SetWorkflowInstanceId()
    {
        var asset = CreateAcquired();
        var workflowInstanceId = Guid.NewGuid();

        asset.AttachWorkflowInstance(workflowInstanceId, ActorId);

        asset.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    // ---------- Capitalize / RejectCapitalization ----------

    [Fact]
    public void Capitalize_Should_Throw_When_NotAcquired()
    {
        var asset = CreateDraft();

        var act = () => asset.Capitalize(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void Capitalize_Should_Throw_When_VoucherIdEmpty()
    {
        var asset = CreateAcquired();

        var act = () => asset.Capitalize(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Capitalize_Should_TransitionToInService_And_FreezeCapitalizedCostAsPosted()
    {
        var asset = CreateAcquired(10_000m);
        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);
        var voucherId = Guid.NewGuid();

        asset.Capitalize(voucherId, ActorId);

        asset.Status.Should().Be(FixedAssetStatus.InService);
        asset.CapitalizationVoucherId.Should().Be(voucherId);
        asset.CapitalizedCostAsPosted.Should().Be(10_000m);
        asset.PendingFiscalPeriodId.Should().BeNull();
        asset.PendingPostingDate.Should().BeNull();
        asset.PendingOffsetAccountId.Should().BeNull();
        asset.StatusHistory.Should().Contain(h => h.FromStatus == FixedAssetStatus.Acquired && h.ToStatus == FixedAssetStatus.InService);
    }

    [Fact]
    public void RejectCapitalization_Should_Throw_When_NotAcquired()
    {
        var asset = CreateDraft();

        var act = () => asset.RejectCapitalization("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void RejectCapitalization_Should_Throw_When_ReasonMissing()
    {
        var asset = CreateAcquired();

        var act = () => asset.RejectCapitalization(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void RejectCapitalization_Should_ReturnToAcquired_And_ClearStaging()
    {
        var asset = CreateAcquired();
        asset.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId);
        asset.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        asset.RejectCapitalization("Missing documentation", ActorId);

        asset.Status.Should().Be(FixedAssetStatus.Acquired);
        asset.WorkflowInstanceId.Should().BeNull();
        asset.PendingFiscalPeriodId.Should().BeNull();
        asset.CapitalizationVoucherId.Should().BeNull();
    }

    // ---------- Transfer ----------

    [Theory]
    [InlineData(FixedAssetStatus.Draft)]
    [InlineData(FixedAssetStatus.Acquired)]
    public void Transfer_Should_Throw_When_NotInService(FixedAssetStatus status)
    {
        var asset = status == FixedAssetStatus.Draft ? CreateDraft() : CreateAcquired();

        var act = () => asset.Transfer("Warehouse B", null, "Jane Doe", "move", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_TRANSFER_INVALID_STATE");
    }

    [Fact]
    public void Transfer_Should_Throw_When_NoChange()
    {
        var asset = CreateInService();

        var act = () => asset.Transfer("Warehouse A", null, "John Doe", "no-op", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_TRANSFER_NO_CHANGE");
    }

    [Fact]
    public void Transfer_Should_AppendHistory_And_UpdateCurrentFields()
    {
        var asset = CreateInService();
        var newDepartmentId = Guid.NewGuid();

        asset.Transfer("Warehouse B", newDepartmentId, "Jane Doe", "relocation", ActorId);

        asset.LocationDescription.Should().Be("Warehouse B");
        asset.DepartmentId.Should().Be(newDepartmentId);
        asset.CustodianName.Should().Be("Jane Doe");
        asset.TransferHistory.Should().ContainSingle();

        var entry = asset.TransferHistory.Single();
        entry.FromLocation.Should().Be("Warehouse A");
        entry.ToLocation.Should().Be("Warehouse B");
        entry.FromCustodianName.Should().Be("John Doe");
        entry.ToCustodianName.Should().Be("Jane Doe");
        entry.Reason.Should().Be("relocation");
    }

    [Fact]
    public void Transfer_Should_Not_AppendStatusHistory()
    {
        var asset = CreateInService();
        var historyCountBefore = asset.StatusHistory.Count;

        asset.Transfer("Warehouse B", null, "Jane Doe", "relocation", ActorId);

        asset.StatusHistory.Should().HaveCount(historyCountBefore);
    }

    [Fact]
    public void Transfer_PriorHistoryRows_Should_RemainUnchanged_AfterSecondTransfer()
    {
        var asset = CreateInService();
        asset.Transfer("Warehouse B", null, "Jane Doe", "first move", ActorId);
        var firstEntry = asset.TransferHistory.Single();

        asset.Transfer("Warehouse C", null, "Jack Doe", "second move", ActorId);

        asset.TransferHistory.Should().HaveCount(2);
        asset.TransferHistory.Should().Contain(h => h.Id == firstEntry.Id && h.ToLocation == "Warehouse B");
    }

    // ---------- Revalue ----------

    [Theory]
    [InlineData(FixedAssetStatus.Draft)]
    [InlineData(FixedAssetStatus.Acquired)]
    public void Revalue_Should_Throw_When_NotInService(FixedAssetStatus status)
    {
        var asset = status == FixedAssetStatus.Draft ? CreateDraft() : CreateAcquired();

        var act = () => asset.Revalue(5_000m, "reason", "Appraiser", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_REVALUATION_INVALID_STATE");
    }

    [Fact]
    public void Revalue_Should_Throw_When_NewValueNegative()
    {
        var asset = CreateInService();

        var act = () => asset.Revalue(-1m, "reason", "Appraiser", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_REVALUATION_VALUE_INVALID");
    }

    [Fact]
    public void Revalue_Should_AllowZero()
    {
        var asset = CreateInService();

        asset.Revalue(0m, "written off", "Appraiser", ActorId);

        asset.ValuationHistory.Should().ContainSingle(h => h.NewValue == 0m);
    }

    [Fact]
    public void Revalue_Should_AppendValuationHistory_UsingCapitalizedCostAsPreviousValue_FirstTime()
    {
        var asset = CreateInService(10_000m);

        asset.Revalue(12_000m, "market adjustment", "Appraiser Co.", ActorId);

        var entry = asset.ValuationHistory.Single();
        entry.PreviousValue.Should().Be(10_000m);
        entry.NewValue.Should().Be(12_000m);
        entry.RevaluationReason.Should().Be("market adjustment");
        entry.AppraisedBy.Should().Be("Appraiser Co.");
    }

    [Fact]
    public void Revalue_Should_UsePriorValuationAsPreviousValue_OnSubsequentCalls()
    {
        var asset = CreateInService(10_000m);
        asset.Revalue(12_000m, "first", "Appraiser", ActorId);

        asset.Revalue(9_000m, "second", "Appraiser", ActorId);

        var second = asset.ValuationHistory.Last();
        second.PreviousValue.Should().Be(12_000m);
        second.NewValue.Should().Be(9_000m);
    }

    [Fact]
    public void Revalue_Should_Not_CreateVoucherOrChangeCapitalizedCostAsPosted()
    {
        var asset = CreateInService(10_000m);
        var postedBefore = asset.CapitalizedCostAsPosted;
        var voucherBefore = asset.CapitalizationVoucherId;

        asset.Revalue(20_000m, "reason", "Appraiser", ActorId);

        asset.CapitalizedCostAsPosted.Should().Be(postedBefore);
        asset.CapitalizationVoucherId.Should().Be(voucherBefore);
        asset.DisposalVoucherId.Should().BeNull();
    }

    // ---------- SubmitForDisposal ----------

    [Theory]
    [InlineData(FixedAssetStatus.Draft)]
    [InlineData(FixedAssetStatus.Acquired)]
    public void SubmitForDisposal_Should_Throw_When_NotInService(FixedAssetStatus status)
    {
        var asset = status == FixedAssetStatus.Draft ? CreateDraft() : CreateAcquired();

        var act = () => asset.SubmitForDisposal(
            DisposalKind.Sale, 1_000m, "reason", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void SubmitForDisposal_Should_Throw_When_SaleProceedsNegative()
    {
        var asset = CreateInService();

        var act = () => asset.SubmitForDisposal(
            DisposalKind.Sale, -1m, "reason", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_DISPOSAL_PROCEEDS_INVALID");
    }

    [Fact]
    public void SubmitForDisposal_Should_AllowZeroProceeds_ForSale()
    {
        var asset = CreateInService();

        asset.SubmitForDisposal(DisposalKind.Sale, 0m, "worthless but sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        asset.PendingDisposalKind.Should().Be(DisposalKind.Sale);
        asset.PendingDisposalProceeds.Should().Be(0m);
    }

    [Fact]
    public void SubmitForDisposal_Should_ForceZeroProceeds_ForRetirement_EvenIfCallerSuppliesProceeds()
    {
        var asset = CreateInService();

        asset.SubmitForDisposal(DisposalKind.Retirement, 500m, "scrap", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        asset.PendingDisposalKind.Should().Be(DisposalKind.Retirement);
        asset.PendingDisposalProceeds.Should().Be(0m);
    }

    [Fact]
    public void SubmitForDisposal_Should_StagePendingFields()
    {
        var asset = CreateInService();

        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        asset.PendingFiscalPeriodId.Should().Be(FiscalPeriodId);
        asset.PendingPostingDate.Should().Be(PostingDate);
        asset.PendingOffsetAccountId.Should().Be(OffsetAccountId);
        asset.PendingDisposalReason.Should().Be("sold");
        asset.Status.Should().Be(FixedAssetStatus.InService);
    }

    // ---------- Dispose / Retire / RejectDisposal ----------

    [Fact]
    public void Dispose_Should_Throw_When_NotInService()
    {
        var asset = CreateAcquired();

        var act = () => asset.Dispose(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void Dispose_Should_Throw_When_VoucherIdEmpty()
    {
        var asset = CreateInService();
        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        var act = () => asset.Dispose(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Dispose_Should_TransitionToDisposed_And_SetProceeds()
    {
        var asset = CreateInService(10_000m);
        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);
        var voucherId = Guid.NewGuid();

        asset.Dispose(voucherId, ActorId);

        asset.Status.Should().Be(FixedAssetStatus.Disposed);
        asset.DisposalVoucherId.Should().Be(voucherId);
        asset.DisposalProceeds.Should().Be(12_000m);
        asset.DisposalReason.Should().Be("sold");
        asset.PendingDisposalKind.Should().BeNull();
        asset.StatusHistory.Should().Contain(h => h.FromStatus == FixedAssetStatus.InService && h.ToStatus == FixedAssetStatus.Disposed);
    }

    [Fact]
    public void Retire_Should_Throw_When_NotInService()
    {
        var asset = CreateAcquired();

        var act = () => asset.Retire(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void Retire_Should_Throw_When_VoucherIdEmpty()
    {
        var asset = CreateInService();
        asset.SubmitForDisposal(DisposalKind.Retirement, 0m, "scrap", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        var act = () => asset.Retire(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_VOUCHER_REQUIRED");
    }

    [Fact]
    public void Retire_Should_TransitionToRetired_With_ZeroProceeds()
    {
        var asset = CreateInService(10_000m);
        asset.SubmitForDisposal(DisposalKind.Retirement, 0m, "scrap", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);
        var voucherId = Guid.NewGuid();

        asset.Retire(voucherId, ActorId);

        asset.Status.Should().Be(FixedAssetStatus.Retired);
        asset.DisposalVoucherId.Should().Be(voucherId);
        asset.DisposalProceeds.Should().Be(0m);
        asset.RetirementReason.Should().Be("scrap");
        asset.StatusHistory.Should().Contain(h => h.FromStatus == FixedAssetStatus.InService && h.ToStatus == FixedAssetStatus.Retired);
    }

    [Fact]
    public void RejectDisposal_Should_Throw_When_NotInService()
    {
        var asset = CreateAcquired();

        var act = () => asset.RejectDisposal("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FIXED_ASSET_INVALID_TRANSITION");
    }

    [Fact]
    public void RejectDisposal_Should_Throw_When_ReasonMissing()
    {
        var asset = CreateInService();
        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);

        var act = () => asset.RejectDisposal(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FIXED_ASSET_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void RejectDisposal_Should_ReturnToInService_And_ClearStaging()
    {
        var asset = CreateInService();
        asset.SubmitForDisposal(DisposalKind.Sale, 12_000m, "sold", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId);
        asset.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        asset.RejectDisposal("Board declined", ActorId);

        asset.Status.Should().Be(FixedAssetStatus.InService);
        asset.WorkflowInstanceId.Should().BeNull();
        asset.PendingDisposalKind.Should().BeNull();
        asset.DisposalVoucherId.Should().BeNull();
    }

    // ---------- Terminal-state immutability ----------

    public static IEnumerable<object[]> MutatingOperations()
    {
        yield return new object[]
        {
            "Update", (Action<FixedAsset>)(a => a.Update("New Name", null, null, null, null, null, ActorId))
        };
        yield return new object[]
        {
            "Acquire", (Action<FixedAsset>)(a => a.Acquire(AcquisitionDate, 1_000m, SupplierId, SupplierInvoiceId, CurrencyId, ActorId))
        };
        yield return new object[]
        {
            "AddAdditionalCost", (Action<FixedAsset>)(a => a.AddAdditionalCost(100m, ActorId))
        };
        yield return new object[]
        {
            "SubmitForCapitalization", (Action<FixedAsset>)(a => a.SubmitForCapitalization(FiscalPeriodId, PostingDate, OffsetAccountId, ActorId))
        };
        yield return new object[]
        {
            "AttachWorkflowInstance", (Action<FixedAsset>)(a => a.AttachWorkflowInstance(Guid.NewGuid(), ActorId))
        };
        yield return new object[]
        {
            "Capitalize", (Action<FixedAsset>)(a => a.Capitalize(Guid.NewGuid(), ActorId))
        };
        yield return new object[]
        {
            "RejectCapitalization", (Action<FixedAsset>)(a => a.RejectCapitalization("reason", ActorId))
        };
        yield return new object[]
        {
            "Transfer", (Action<FixedAsset>)(a => a.Transfer("Somewhere Else", null, "Someone Else", "reason", ActorId))
        };
        yield return new object[]
        {
            "Revalue", (Action<FixedAsset>)(a => a.Revalue(1_000m, "reason", "Appraiser", ActorId))
        };
        yield return new object[]
        {
            "SubmitForDisposal",
            (Action<FixedAsset>)(a => a.SubmitForDisposal(
                DisposalKind.Sale, 1_000m, "reason", FiscalPeriodId, PostingDate, OffsetAccountId, GainLossAccountId, ActorId))
        };
        yield return new object[]
        {
            "Dispose", (Action<FixedAsset>)(a => a.Dispose(Guid.NewGuid(), ActorId))
        };
        yield return new object[]
        {
            "Retire", (Action<FixedAsset>)(a => a.Retire(Guid.NewGuid(), ActorId))
        };
        yield return new object[]
        {
            "RejectDisposal", (Action<FixedAsset>)(a => a.RejectDisposal("reason", ActorId))
        };
    }

    [Theory]
    [MemberData(nameof(MutatingOperations))]
    public void MutatingOperation_Should_Throw_TerminalStateImmutable_When_Disposed(string operationName, Action<FixedAsset> operation)
    {
        var asset = CreateDisposed();

        var act = () => operation(asset);

        act.Should().Throw<BusinessRuleViolationException>($"{operationName} must be blocked once Disposed")
            .Where(e => e.ErrorCode == "FIXED_ASSET_TERMINAL_STATE_IMMUTABLE");
    }

    [Theory]
    [MemberData(nameof(MutatingOperations))]
    public void MutatingOperation_Should_Throw_TerminalStateImmutable_When_Retired(string operationName, Action<FixedAsset> operation)
    {
        var asset = CreateRetired();

        var act = () => operation(asset);

        act.Should().Throw<BusinessRuleViolationException>($"{operationName} must be blocked once Retired")
            .Where(e => e.ErrorCode == "FIXED_ASSET_TERMINAL_STATE_IMMUTABLE");
    }
}
