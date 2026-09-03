using ERP.Modules.Finance.Domain.Depreciation.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// Aggregate Root. Company-owned, header + owned <see cref="DepreciationRunLine"/>[] - one execution of
/// depreciation processing (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model).
/// Mirrors Voucher's own approvable-document shape. Never updates General Ledger directly - Post only ever
/// records a VoucherId reference per Line, the real accounting Voucher is created and Posted by
/// DepreciationPostingService (Application layer) exclusively through CreateVoucherCommand/
/// VoucherPostingService.PostAsync (Business Rule 10).
///
/// DEVIATION: Scope is stored as a <see cref="DepreciationRunScopeType"/> discriminator plus a nullable
/// ScopeAssetCategoryId and a comma-joined ScopeAssetIdsCsv string for the explicit-Asset-list mode - the
/// spec's own Domain Model text explicitly allows "a simple comma-joined string column... whichever fits this
/// codebase's existing conventions best" when no existing list-of-ids precedent exists; a scan of Budget's own
/// BudgetLine and every other Finance aggregate found no existing multi-id list field to mirror instead.
/// </summary>
public sealed class DepreciationRun : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<DepreciationRunLine> _lines = [];

    public string RunNumber { get; private set; } = null!;

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly RunDate { get; private set; }

    public DepreciationRunScopeType ScopeType { get; private set; }

    public Guid? ScopeAssetCategoryId { get; private set; }

    /// <summary>Comma-joined FixedAssetId list, populated only when ScopeType == ExplicitAssets - see this
    /// class's own DEVIATION doc comment.</summary>
    public string? ScopeAssetIdsCsv { get; private set; }

    public IReadOnlyList<Guid> ScopeAssetIds =>
        string.IsNullOrWhiteSpace(ScopeAssetIdsCsv)
            ? []
            : ScopeAssetIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();

    public DepreciationRunStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<DepreciationRunLine> Lines => _lines.AsReadOnly();

    private DepreciationRun()
    {
    }

    private DepreciationRun(
        Guid id, Guid tenantId, Guid companyId, string runNumber, Guid fiscalPeriodId, DateOnly runDate, DepreciationRunScopeType scopeType,
        Guid? scopeAssetCategoryId, IReadOnlyList<Guid> scopeAssetIds, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        RunNumber = runNumber;
        FiscalPeriodId = fiscalPeriodId;
        RunDate = runDate;
        ScopeType = scopeType;
        ScopeAssetCategoryId = scopeAssetCategoryId;
        ScopeAssetIdsCsv = scopeAssetIds.Count == 0 ? null : string.Join(',', scopeAssetIds);
        Status = DepreciationRunStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Persists a Draft Run + its Lines from an already-computed Preview result (Lifecycle - Preview a
    /// Run/the Draft persisted by CreateDepreciationRunCommand) - this factory performs no eligibility
    /// computation itself, it only snapshots what the Application-layer Preview already determined.</summary>
    public static DepreciationRun Create(
        Guid tenantId, Guid companyId, string runNumber, Guid fiscalPeriodId, DateOnly runDate, DepreciationRunScopeType scopeType,
        Guid? scopeAssetCategoryId, IReadOnlyList<Guid> scopeAssetIds, IReadOnlyList<DepreciationRunLineInput> lineInputs, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(runNumber))
        {
            throw new DomainException("DEPRECIATION_RUN_NUMBER_REQUIRED", "A Run Number is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("DEPRECIATION_RUN_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        var run = new DepreciationRun(
            Guid.NewGuid(), tenantId, companyId, runNumber.Trim(), fiscalPeriodId, runDate, scopeType, scopeAssetCategoryId, scopeAssetIds,
            createdBy);

        foreach (var input in lineInputs)
        {
            run._lines.Add(new DepreciationRunLine(
                run.Id, input.FixedAssetId, input.DepreciationScheduleId, input.DepreciationSchedulePeriodId, input.DepreciationAmount,
                input.Outcome, input.SkipReason, input.FailureReason));
        }

        run.RaiseDomainEvent(new DepreciationRunPreviewed(run.Id, tenantId, companyId, run.RunNumber));

        return run;
    }

    /// <summary>Draft -> PendingApproval (Lifecycle - Submit a Run). Starting the Workflow approval instance
    /// itself is the Application layer's own responsibility (IWorkflowService), mirroring FixedAsset's own
    /// Submit/AttachWorkflowInstance split.</summary>
    public void Submit(Guid actorId)
    {
        if (Status != DepreciationRunStatus.Draft)
        {
            throw new BusinessRuleViolationException("DEPRECIATION_RUN_INVALID_TRANSITION", "Only a Draft Depreciation Run can be Submitted.");
        }

        Status = DepreciationRunStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationRunSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (workflowInstanceId == Guid.Empty)
        {
            throw new DomainException("DEPRECIATION_RUN_WORKFLOW_INSTANCE_REQUIRED", "A Workflow Instance reference is required.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Business Rule 2 (Idempotency): a Domain guard on Status != PendingApproval - a retried Post
    /// call has no additional effect, it simply fails loudly rather than double-posting.</summary>
    public void Post(Guid voucherId, Guid actorId)
    {
        if (Status != DepreciationRunStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_RUN_INVALID_TRANSITION", "Only a Depreciation Run pending approval can be Posted.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("DEPRECIATION_RUN_VOUCHER_REQUIRED", "A Voucher reference is required to Post a Depreciation Run.");
        }

        Status = DepreciationRunStatus.Posted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationRunPosted(Id, voucherId));
    }

    /// <summary>A Rejected outcome leaves the Run Rejected and every Schedule Period untouched (Lifecycle -
    /// Post), re-Previewable/re-Submittable from a fresh Run.</summary>
    public void Reject(string reason, Guid actorId)
    {
        if (Status != DepreciationRunStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_RUN_INVALID_TRANSITION", "Only a Depreciation Run pending approval can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("DEPRECIATION_RUN_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        RejectionReason = reason.Trim();
        Status = DepreciationRunStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationRunRejected(Id, RejectionReason));
    }

    public void MarkLinePosted(Guid lineId, Guid voucherId, Guid depreciationSchedulePeriodId, Guid actorId)
    {
        var line = _lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new EntityNotFoundException("DepreciationRunLine", lineId);

        line.MarkPosted(voucherId, depreciationSchedulePeriodId);
        MarkUpdated(actorId);
    }

    public void MarkLineFailed(Guid lineId, string reason, Guid actorId)
    {
        var line = _lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new EntityNotFoundException("DepreciationRunLine", lineId);

        line.MarkFailed(reason);
        MarkUpdated(actorId);
    }
}
