using ERP.Modules.Finance.Domain.ExchangeDifference.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.ExchangeDifference;

/// <summary>
/// Aggregate Root. Company-owned, header + owned <see cref="RevaluationResult"/>[] - one execution of Foreign
/// Currency Revaluation / realized exchange difference recognition
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Domain Model). Mirrors
/// <see cref="Depreciation.DepreciationRun"/>'s approvable-document shape exactly.
///
/// Never updates General Ledger directly (Business Rule 5): Post only ever records a VoucherId reference; the
/// real accounting Voucher is created and Posted by ExchangeDifferencePostingService (Application layer)
/// exclusively through CreateVoucherCommand/VoucherPostingService.PostAsync, and Reverse exclusively through
/// the pre-existing ReverseVoucherCommand.
///
/// DEVIATION: the ExplicitAccounts scope is stored as a comma-joined <see cref="ScopeAccountIdsCsv"/> string,
/// the identical documented deviation DepreciationRun.ScopeAssetIdsCsv already established - this codebase has
/// no existing list-of-ids column convention to mirror instead.
/// </summary>
public sealed class RevaluationRun : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<RevaluationResult> _results = [];

    public string RunNumber { get; private set; } = null!;

    /// <summary>Immutable after Create (Business Rule 2).</summary>
    public ExchangeDifferenceType DifferenceType { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    /// <summary>The rate date for Unrealized revaluation, and the posting date of the Run's own Voucher.</summary>
    public DateOnly RevaluationDate { get; private set; }

    public RevaluationScopeType ScopeType { get; private set; }

    public Guid? ScopeCurrencyId { get; private set; }

    /// <summary>Comma-joined AccountId list, populated only when ScopeType == ExplicitAccounts - see this
    /// class's own DEVIATION doc comment.</summary>
    public string? ScopeAccountIdsCsv { get; private set; }

    public IReadOnlyList<Guid> ScopeAccountIds =>
        string.IsNullOrWhiteSpace(ScopeAccountIdsCsv)
            ? []
            : ScopeAccountIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();

    /// <summary>An ordinary Chart of Accounts Account (Business Rule 9) - no new master data. May equal
    /// <see cref="ExchangeLossAccountId"/>; a single combined "Exchange Difference" account is legitimate.</summary>
    public Guid ExchangeGainAccountId { get; private set; }

    public Guid ExchangeLossAccountId { get; private set; }

    public RevaluationRunStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    /// <summary>A reference only, never a second posting engine (Business Rule 5).</summary>
    public Guid? VoucherId { get; private set; }

    public Guid? ReversalVoucherId { get; private set; }

    public string? ReversalReason { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<RevaluationResult> Results => _results.AsReadOnly();

    public decimal TotalExchangeGain => _results
        .Where(r => r.DifferenceOutcome == ExchangeDifferenceOutcome.Gain)
        .Sum(r => Math.Abs(r.ExchangeDifferenceAmount));

    public decimal TotalExchangeLoss => _results
        .Where(r => r.DifferenceOutcome == ExchangeDifferenceOutcome.Loss)
        .Sum(r => Math.Abs(r.ExchangeDifferenceAmount));

    private RevaluationRun()
    {
    }

    private RevaluationRun(
        Guid id, Guid tenantId, Guid companyId, string runNumber, ExchangeDifferenceType differenceType, Guid fiscalPeriodId,
        DateOnly revaluationDate, RevaluationScopeType scopeType, Guid? scopeCurrencyId, IReadOnlyList<Guid> scopeAccountIds,
        Guid exchangeGainAccountId, Guid exchangeLossAccountId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        RunNumber = runNumber;
        DifferenceType = differenceType;
        FiscalPeriodId = fiscalPeriodId;
        RevaluationDate = revaluationDate;
        ScopeType = scopeType;
        ScopeCurrencyId = scopeCurrencyId;
        ScopeAccountIdsCsv = scopeAccountIds.Count == 0 ? null : string.Join(',', scopeAccountIds);
        ExchangeGainAccountId = exchangeGainAccountId;
        ExchangeLossAccountId = exchangeLossAccountId;
        Status = RevaluationRunStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Persists a Draft Run + its Results from an already-computed Preview (Lifecycle - "Create a
    /// Run"). This factory performs no eligibility computation and no currency conversion of its own; it only
    /// snapshots what the Application-layer Preview already determined.</summary>
    public static RevaluationRun Create(
        Guid tenantId, Guid companyId, string runNumber, ExchangeDifferenceType differenceType, Guid fiscalPeriodId, DateOnly revaluationDate,
        RevaluationScopeType scopeType, Guid? scopeCurrencyId, IReadOnlyList<Guid> scopeAccountIds, Guid exchangeGainAccountId,
        Guid exchangeLossAccountId, IReadOnlyList<RevaluationResultInput> resultInputs, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(runNumber))
        {
            throw new DomainException("REVALUATION_RUN_NUMBER_REQUIRED", "A Run Number is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("REVALUATION_RUN_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (exchangeGainAccountId == Guid.Empty || exchangeLossAccountId == Guid.Empty)
        {
            throw new DomainException(
                "REVALUATION_RUN_EXCHANGE_ACCOUNT_REQUIRED", "An Exchange Gain Account and an Exchange Loss Account are both required.");
        }

        EnsureScopeMatchesDifferenceType(differenceType, scopeType);

        var run = new RevaluationRun(
            Guid.NewGuid(), tenantId, companyId, runNumber.Trim(), differenceType, fiscalPeriodId, revaluationDate, scopeType, scopeCurrencyId,
            scopeAccountIds, exchangeGainAccountId, exchangeLossAccountId, createdBy);

        foreach (var input in resultInputs)
        {
            run._results.Add(new RevaluationResult(run.Id, companyId, input));
        }

        run.RaiseDomainEvent(new RevaluationRunCreated(run.Id, tenantId, companyId, run.RunNumber, differenceType));

        return run;
    }

    /// <summary>Business Rule 2 / Validation Rules: ExplicitSettlements is meaningful only for a Realized Run,
    /// and the three balance-based scopes only for an Unrealized one. Enforced in the Domain so no Application
    /// path can construct a nonsensical Run.</summary>
    public static void EnsureScopeMatchesDifferenceType(ExchangeDifferenceType differenceType, RevaluationScopeType scopeType)
    {
        var settlementScope = scopeType == RevaluationScopeType.ExplicitSettlements;
        var realized = differenceType == ExchangeDifferenceType.Realized;

        if (settlementScope != realized)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_SCOPE_TYPE_MISMATCH",
                "A Realized Revaluation Run must use the ExplicitSettlements scope, and an Unrealized Run must not.");
        }
    }

    /// <summary>Draft -> PendingApproval (Lifecycle - "Submit a Run"). Starting the Workflow approval instance
    /// itself is the Application layer's own responsibility (IWorkflowService), mirroring DepreciationRun's own
    /// Submit/AttachWorkflowInstance split.</summary>
    public void Submit(Guid actorId)
    {
        if (Status != RevaluationRunStatus.Draft)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_INVALID_TRANSITION", "Only a Draft Revaluation Run can be Submitted.");
        }

        Status = RevaluationRunStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RevaluationRunSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (workflowInstanceId == Guid.Empty)
        {
            throw new DomainException("REVALUATION_RUN_WORKFLOW_INSTANCE_REQUIRED", "A Workflow Instance reference is required.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Business Rule 3 (Idempotency at the aggregate level): a retried Post has no additional effect -
    /// it fails loudly rather than double-posting.</summary>
    public void Post(Guid voucherId, Guid actorId)
    {
        if (Status != RevaluationRunStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_INVALID_TRANSITION", "Only a Revaluation Run pending approval can be Posted.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("REVALUATION_RUN_VOUCHER_REQUIRED", "A Voucher reference is required to Post a Revaluation Run.");
        }

        Status = RevaluationRunStatus.Posted;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RevaluationRunPosted(Id, voucherId, TotalExchangeGain, TotalExchangeLoss));
    }

    /// <summary>A Rejected outcome leaves every balance untouched and the period fully revaluable from a fresh
    /// Run (Lifecycle - "Post").</summary>
    public void Reject(string reason, Guid actorId)
    {
        if (Status != RevaluationRunStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_INVALID_TRANSITION", "Only a Revaluation Run pending approval can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("REVALUATION_RUN_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        RejectionReason = reason.Trim();
        Status = RevaluationRunStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RevaluationRunRejected(Id, RejectionReason));
    }

    /// <summary>
    /// Posted -> Reversed (Lifecycle - "Reverse"). The reversing Voucher itself is created by the Application
    /// layer through the pre-existing ReverseVoucherCommand before this is called - never a delete, never an
    /// edit of the original Voucher (Business Rule 14).
    ///
    /// Clears every Result's own PostedIdempotencyKey so the (Account, Period) / settlement becomes legitimately
    /// revaluable again, while leaving Outcome == Posted and every computed amount untouched: the history row is
    /// preserved verbatim, the reversal is recorded alongside it (Business Rule 12).
    /// </summary>
    public void Reverse(Guid reversalVoucherId, string reason, Guid actorId)
    {
        if (Status != RevaluationRunStatus.Posted)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_INVALID_TRANSITION", "Only a Posted Revaluation Run can be Reversed.");
        }

        if (reversalVoucherId == Guid.Empty)
        {
            throw new DomainException("REVALUATION_RUN_VOUCHER_REQUIRED", "A reversing Voucher reference is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("REVALUATION_RUN_REVERSAL_REASON_REQUIRED", "A Reversal Reason is required.");
        }

        foreach (var result in _results.Where(r => r.PostedIdempotencyKey is not null))
        {
            result.ClearPostedIdempotencyKey();
        }

        ReversalVoucherId = reversalVoucherId;
        ReversalReason = reason.Trim();
        Status = RevaluationRunStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RevaluationRunReversed(Id, reversalVoucherId, ReversalReason));
    }

    public void MarkResultPosted(Guid resultId, Guid voucherId, Guid actorId)
    {
        var result = _results.FirstOrDefault(r => r.Id == resultId)
            ?? throw new EntityNotFoundException("RevaluationResult", resultId);

        result.MarkPosted(voucherId);
        MarkUpdated(actorId);
    }

    public void MarkResultFailed(Guid resultId, string reason, Guid actorId)
    {
        var result = _results.FirstOrDefault(r => r.Id == resultId)
            ?? throw new EntityNotFoundException("RevaluationResult", resultId);

        result.MarkFailed(reason);
        MarkUpdated(actorId);
    }
}
