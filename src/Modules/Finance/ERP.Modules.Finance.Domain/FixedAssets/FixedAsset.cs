using ERP.Modules.Finance.Domain.FixedAssets.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>
/// Aggregate Root. Company-owned, header + three owned append-only history collections
/// (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain Model). Fixed Asset owns the asset
/// master and its lifecycle only - it never updates General Ledger directly; Capitalize/Dispose/Retire only
/// ever store a VoucherId reference, the real accounting Voucher is created and Posted by
/// FixedAssetPostingService (Application layer) exclusively through CreateVoucherCommand/
/// VoucherPostingService.PostAsync (Business Rule 10). AssetNumber is generated in-module by
/// IAssetNumberGenerator, never caller-supplied (Business Rule 1) - the Application layer passes the already-
/// generated number into Create. Account existence/IsPostingAllowed/Active/AccountGroup validation,
/// Supplier/Department/Currency cross-module validation, AssetCategory Active validation, and
/// FiscalPeriod.Status == Open validation are all the Application layer's own responsibility - this Domain
/// layer never touches any repository.
///
/// Status intentionally has no persisted "pending" member (see <see cref="FixedAssetStatus"/>'s own doc
/// comment) - <see cref="WorkflowInstanceId"/> marks "an approval is outstanding", and the Application
/// layer's repository-level optimistic concurrency (RowVersion) is what actually blocks a second concurrent
/// Submit call, per the spec's own Edge Cases section.
/// </summary>
public sealed class FixedAsset : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<AssetTransferHistory> _transferHistory = [];
    private readonly List<AssetValuationHistory> _valuationHistory = [];
    private readonly List<AssetStatusHistory> _statusHistory = [];

    public string AssetNumber { get; private set; } = null!;

    public string AssetName { get; private set; } = null!;

    public Guid AssetCategoryId { get; private set; }

    public DateOnly? AcquisitionDate { get; private set; }

    public decimal AcquisitionCost { get; private set; }

    /// <summary>Running total of capitalized post-acquisition costs - appended to, never replaced
    /// (Business Rule 3).</summary>
    public decimal AdditionalCost { get; private set; }

    /// <summary>Current computed cost (AcquisitionCost + AdditionalCost) - may diverge from
    /// <see cref="CapitalizedCostAsPosted"/> once AddAdditionalCost is called after Capitalization
    /// (Edge Cases); this is the "current computed" amount, never conflated with the frozen posted
    /// amount.</summary>
    public decimal CapitalizedCost => AcquisitionCost + AdditionalCost;

    /// <summary>The amount actually posted to the Fixed Asset control Account at Capitalize - frozen at that
    /// moment, never recomputed afterward (Domain Model).</summary>
    public decimal? CapitalizedCostAsPosted { get; private set; }

    public Guid? SupplierId { get; private set; }

    public Guid? SupplierInvoiceId { get; private set; }

    public Guid? WarehouseLocationId { get; private set; }

    public string? LocationDescription { get; private set; }

    public Guid? DepartmentId { get; private set; }

    public string? CustodianName { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public FixedAssetStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? CapitalizationVoucherId { get; private set; }

    public Guid? DisposalVoucherId { get; private set; }

    public DateOnly? DisposalDate { get; private set; }

    public decimal? DisposalProceeds { get; private set; }

    public string? DisposalReason { get; private set; }

    public DateOnly? RetirementDate { get; private set; }

    public string? RetirementReason { get; private set; }

    public string? Remark { get; private set; }

    /// <summary>Declared by SubmitForDisposal, consumed by Dispose/Retire - staging fields for the values the
    /// spec's own Domain Model documents as "set only by Dispose"/"set only by Retire", not by Submit.</summary>
    public DisposalKind? PendingDisposalKind { get; private set; }

    public decimal? PendingDisposalProceeds { get; private set; }

    public string? PendingDisposalReason { get; private set; }

    /// <summary>Staged at SubmitForCapitalization/SubmitForDisposal time and consumed by
    /// FixedAssetPostingService when the async Workflow outcome finally arrives - the resolved FiscalPeriod/
    /// PostingDate/Offset/Gain-Loss Account references a command parameter alone cannot carry across that
    /// asynchronous boundary (only one of Capitalization/Disposal is ever pending at a time, per
    /// WorkflowInstanceId's own single-field reuse).</summary>
    public Guid? PendingFiscalPeriodId { get; private set; }

    public DateOnly? PendingPostingDate { get; private set; }

    public Guid? PendingOffsetAccountId { get; private set; }

    public Guid? PendingGainLossAccountId { get; private set; }

    public IReadOnlyCollection<AssetTransferHistory> TransferHistory => _transferHistory.AsReadOnly();

    public IReadOnlyCollection<AssetValuationHistory> ValuationHistory => _valuationHistory.AsReadOnly();

    public IReadOnlyCollection<AssetStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    private FixedAsset()
    {
    }

    private FixedAsset(
        Guid id, Guid tenantId, Guid companyId, string assetNumber, string assetName, Guid assetCategoryId, Guid? warehouseLocationId,
        string? locationDescription, Guid? departmentId, string? custodianName, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        AssetNumber = assetNumber;
        AssetName = assetName;
        AssetCategoryId = assetCategoryId;
        WarehouseLocationId = warehouseLocationId;
        LocationDescription = locationDescription;
        DepartmentId = departmentId;
        CustodianName = custodianName;
        Remark = remark;
        Status = FixedAssetStatus.Draft;
        MarkCreated(createdBy);
    }

    public static FixedAsset Create(
        Guid tenantId, Guid companyId, string assetNumber, string assetName, Guid assetCategoryId, Guid? warehouseLocationId,
        string? locationDescription, Guid? departmentId, string? custodianName, string? remark, Guid createdBy)
    {
        RequireField(assetNumber, "FIXED_ASSET_NUMBER_REQUIRED", "An Asset Number is required.");
        RequireField(assetName, "FIXED_ASSET_NAME_REQUIRED", "An Asset Name is required.");

        if (assetCategoryId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_CATEGORY_REQUIRED", "An Asset Category is required.");
        }

        var asset = new FixedAsset(
            Guid.NewGuid(), tenantId, companyId, assetNumber.Trim(), assetName.Trim(), assetCategoryId, warehouseLocationId,
            locationDescription?.Trim(), departmentId, custodianName?.Trim(), remark?.Trim(), createdBy);

        asset.RaiseDomainEvent(new FixedAssetCreated(asset.Id, tenantId, companyId, asset.AssetNumber, assetCategoryId));

        return asset;
    }

    /// <summary>Permitted only Draft/Acquired (Lifecycle) - every state from Capitalized onward is
    /// change-only-through-a-named-transition.</summary>
    public void Update(
        string assetName, Guid? warehouseLocationId, string? locationDescription, Guid? departmentId, string? custodianName,
        string? remark, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status is not (FixedAssetStatus.Draft or FixedAssetStatus.Acquired))
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_INVALID_TRANSITION", "A Fixed Asset can only be Updated while Draft or Acquired.");
        }

        RequireField(assetName, "FIXED_ASSET_NAME_REQUIRED", "An Asset Name is required.");

        AssetName = assetName.Trim();
        WarehouseLocationId = warehouseLocationId;
        LocationDescription = locationDescription?.Trim();
        DepartmentId = departmentId;
        CustodianName = custodianName?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
    }

    /// <summary>Business Rule 2: requires Status = Draft; AcquisitionCost > 0.</summary>
    public void Acquire(DateOnly acquisitionDate, decimal acquisitionCost, Guid? supplierId, Guid? supplierInvoiceId, Guid currencyId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.Draft)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only a Draft Fixed Asset can be Acquired.");
        }

        if (acquisitionCost <= 0)
        {
            throw new DomainException("FIXED_ASSET_ACQUISITION_COST_INVALID", "Acquisition Cost must be positive.");
        }

        if (currencyId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_CURRENCY_REQUIRED", "A Currency is required to Acquire a Fixed Asset.");
        }

        AcquisitionDate = acquisitionDate;
        AcquisitionCost = acquisitionCost;
        SupplierId = supplierId;
        SupplierInvoiceId = supplierInvoiceId;
        CurrencyId = currencyId;

        AppendStatusHistory(FixedAssetStatus.Draft, FixedAssetStatus.Acquired, actorId, null);
        Status = FixedAssetStatus.Acquired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetAcquired(Id, acquisitionCost));
    }

    /// <summary>Business Rule 3: requires Status in {Acquired, InService}; Amount > 0; appends to
    /// AdditionalCost, never replaces it.</summary>
    public void AddAdditionalCost(decimal amount, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status is not (FixedAssetStatus.Acquired or FixedAssetStatus.InService))
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_INVALID_TRANSITION", "Additional Cost can only be added while Acquired or InService.");
        }

        if (amount <= 0)
        {
            throw new DomainException("FIXED_ASSET_ADDITIONAL_COST_INVALID", "Additional Cost Amount must be positive.");
        }

        AdditionalCost += amount;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetAdditionalCostAdded(Id, amount, AdditionalCost));
    }

    /// <summary>Business Rule 4: requires Status = Acquired. FiscalPeriod.Open validation is the Application
    /// layer's own responsibility (FiscalPeriodResolution.RequireOpenAsync) - fiscalPeriodId/postingDate are
    /// staged here so FixedAssetPostingService can use them once the async Workflow outcome arrives.</summary>
    public void SubmitForCapitalization(Guid fiscalPeriodId, DateOnly postingDate, Guid? offsetAccountId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.Acquired)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an Acquired Fixed Asset can be submitted for Capitalization.");
        }

        PendingFiscalPeriodId = fiscalPeriodId;
        PendingPostingDate = postingDate;
        PendingOffsetAccountId = offsetAccountId;

        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetCapitalizationSubmitted(Id));
    }

    /// <summary>Shared by both Capitalization Submit and Disposal Submit - a new WorkflowInstanceId each time
    /// (Domain Model).</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        EnsureNotTerminal();

        if (workflowInstanceId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_WORKFLOW_INSTANCE_REQUIRED", "A Workflow Instance reference is required.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Called only by FixedAssetCapitalizationWorkflowOutcomeHandler after FixedAssetPostingService
    /// has already created and Posted the real Voucher (Business Rule 5/10) - posted immediately, the
    /// Capitalization approval itself is the authorization. Sets InService the same instant Capitalized is
    /// reached (Lifecycle).</summary>
    public void Capitalize(Guid voucherId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.Acquired)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an Acquired Fixed Asset can be Capitalized.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_VOUCHER_REQUIRED", "A Voucher reference is required to Capitalize a Fixed Asset.");
        }

        CapitalizedCostAsPosted = CapitalizedCost;
        CapitalizationVoucherId = voucherId;

        AppendStatusHistory(FixedAssetStatus.Acquired, FixedAssetStatus.InService, actorId, "Capitalized");
        Status = FixedAssetStatus.InService;
        ClearPendingCapitalizationStaging();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetCapitalized(Id, voucherId, CapitalizedCostAsPosted.Value));
    }

    /// <summary>A Rejected Capitalization outcome returns the Asset to Acquired, never destructive
    /// (Lifecycle).</summary>
    public void RejectCapitalization(string reason, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.Acquired)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an Acquired Fixed Asset can have its Capitalization Rejected.");
        }

        RequireField(reason, "FIXED_ASSET_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");

        WorkflowInstanceId = null;
        ClearPendingCapitalizationStaging();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetCapitalizationRejected(Id, reason.Trim()));
    }

    private void ClearPendingCapitalizationStaging()
    {
        PendingFiscalPeriodId = null;
        PendingPostingDate = null;
        PendingOffsetAccountId = null;
    }

    /// <summary>Business Rule 6: requires Status = InService; at least one of ToLocation/ToDepartmentId/
    /// ToCustodianName must differ from the current value (FIXED_ASSET_TRANSFER_NO_CHANGE).</summary>
    public void Transfer(string? toLocation, Guid? toDepartmentId, string? toCustodianName, string? reason, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_TRANSFER_INVALID_STATE", "Only an InService Fixed Asset can be Transferred.");
        }

        var normalizedLocation = string.IsNullOrWhiteSpace(toLocation) ? null : toLocation.Trim();
        var normalizedCustodian = string.IsNullOrWhiteSpace(toCustodianName) ? null : toCustodianName.Trim();

        if (normalizedLocation == LocationDescription && toDepartmentId == DepartmentId && normalizedCustodian == CustodianName)
        {
            throw new BusinessRuleViolationException(
                "FIXED_ASSET_TRANSFER_NO_CHANGE", "A Transfer requires at least one of Location/Department/Custodian to change.");
        }

        _transferHistory.Add(new AssetTransferHistory(
            Id, LocationDescription, normalizedLocation, DepartmentId, toDepartmentId, CustodianName, normalizedCustodian,
            reason?.Trim(), actorId));

        LocationDescription = normalizedLocation;
        DepartmentId = toDepartmentId;
        CustodianName = normalizedCustodian;
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetTransferred(Id));
    }

    /// <summary>Business Rule 7: requires Status = InService; NewValue >= 0. Recorded on AssetValuationHistory
    /// only - does not, by itself, post a Journal Entry (an explicit, documented scope decision).</summary>
    public void Revalue(decimal newValue, string? reason, string? appraisedBy, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_REVALUATION_INVALID_STATE", "Only an InService Fixed Asset can be Revalued.");
        }

        if (newValue < 0)
        {
            throw new DomainException("FIXED_ASSET_REVALUATION_VALUE_INVALID", "Revaluation New Value cannot be negative.");
        }

        var previousValue = _valuationHistory.Count > 0 ? _valuationHistory[^1].NewValue : CapitalizedCost;

        _valuationHistory.Add(new AssetValuationHistory(Id, previousValue, newValue, reason?.Trim(), appraisedBy?.Trim(), actorId));

        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetRevalued(Id, newValue));
    }

    /// <summary>Business Rule 8: requires Status = InService; DisposalKind.Sale requires
    /// DisposalProceeds >= 0. FiscalPeriod.Open validation is the Application layer's own responsibility.
    /// Stages the caller's declared outcome for Dispose/Retire to finalize once approved - the Domain Model's
    /// own DisposalDate/DisposalProceeds/DisposalReason/RetirementDate/RetirementReason fields are set only
    /// by Dispose/Retire, not by Submit.</summary>
    public void SubmitForDisposal(
        DisposalKind disposalKind, decimal disposalProceeds, string? reason, Guid fiscalPeriodId, DateOnly postingDate,
        Guid? offsetAccountId, Guid gainLossAccountId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an InService Fixed Asset can be submitted for Disposal.");
        }

        if (disposalKind == DisposalKind.Sale && disposalProceeds < 0)
        {
            throw new DomainException("FIXED_ASSET_DISPOSAL_PROCEEDS_INVALID", "Disposal Proceeds cannot be negative.");
        }

        PendingDisposalKind = disposalKind;
        PendingDisposalProceeds = disposalKind == DisposalKind.Retirement ? 0m : disposalProceeds;
        PendingDisposalReason = reason?.Trim();
        PendingFiscalPeriodId = fiscalPeriodId;
        PendingPostingDate = postingDate;
        PendingOffsetAccountId = offsetAccountId;
        PendingGainLossAccountId = gainLossAccountId;

        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetDisposalSubmitted(Id, disposalKind));
    }

    /// <summary>Called only by FixedAssetDisposalWorkflowOutcomeHandler after FixedAssetPostingService has
    /// already created and Posted the real Voucher, when the staged outcome was DisposalKind.Sale.</summary>
    public void Dispose(Guid voucherId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an InService Fixed Asset can be Disposed.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_VOUCHER_REQUIRED", "A Voucher reference is required to Dispose a Fixed Asset.");
        }

        DisposalVoucherId = voucherId;
        DisposalDate = DateOnly.FromDateTime(DateTime.UtcNow);
        DisposalProceeds = PendingDisposalProceeds ?? 0m;
        DisposalReason = PendingDisposalReason;

        AppendStatusHistory(FixedAssetStatus.InService, FixedAssetStatus.Disposed, actorId, DisposalReason);
        Status = FixedAssetStatus.Disposed;
        ClearPendingDisposalStaging();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetDisposed(Id, voucherId));
    }

    /// <summary>Called only by FixedAssetDisposalWorkflowOutcomeHandler, when the staged outcome was
    /// DisposalKind.Retirement - identical posting shape to Dispose, differing only in which terminal Status/
    /// reason field is set (Lifecycle).</summary>
    public void Retire(Guid voucherId, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an InService Fixed Asset can be Retired.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("FIXED_ASSET_VOUCHER_REQUIRED", "A Voucher reference is required to Retire a Fixed Asset.");
        }

        DisposalVoucherId = voucherId;
        RetirementDate = DateOnly.FromDateTime(DateTime.UtcNow);
        RetirementReason = PendingDisposalReason;
        DisposalProceeds = 0m;

        AppendStatusHistory(FixedAssetStatus.InService, FixedAssetStatus.Retired, actorId, RetirementReason);
        Status = FixedAssetStatus.Retired;
        ClearPendingDisposalStaging();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetRetired(Id, voucherId));
    }

    /// <summary>A Rejected Disposal outcome returns the Asset to InService, never destructive
    /// (Lifecycle).</summary>
    public void RejectDisposal(string reason, Guid actorId)
    {
        EnsureNotTerminal();

        if (Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_INVALID_TRANSITION", "Only an InService Fixed Asset can have its Disposal Rejected.");
        }

        RequireField(reason, "FIXED_ASSET_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");

        WorkflowInstanceId = null;
        ClearPendingDisposalStaging();
        MarkUpdated(actorId);
        RaiseDomainEvent(new FixedAssetDisposalRejected(Id, reason.Trim()));
    }

    private void ClearPendingDisposalStaging()
    {
        PendingDisposalKind = null;
        PendingDisposalProceeds = null;
        PendingDisposalReason = null;
        PendingFiscalPeriodId = null;
        PendingPostingDate = null;
        PendingOffsetAccountId = null;
        PendingGainLossAccountId = null;
    }

    /// <summary>Business Rule 9: a Disposed/Retired Asset is fully immutable to every other command.</summary>
    private void EnsureNotTerminal()
    {
        if (Status is FixedAssetStatus.Disposed or FixedAssetStatus.Retired)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_TERMINAL_STATE_IMMUTABLE", "A Disposed or Retired Fixed Asset is fully immutable.");
        }
    }

    private void AppendStatusHistory(FixedAssetStatus fromStatus, FixedAssetStatus toStatus, Guid actorId, string? reason) =>
        _statusHistory.Add(new AssetStatusHistory(Id, fromStatus, toStatus, actorId, reason));

    private static void RequireField(string value, string errorCode, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(errorCode, message);
        }
    }
}
