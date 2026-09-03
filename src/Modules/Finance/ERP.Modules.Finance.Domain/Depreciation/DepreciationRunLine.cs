using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// Owned child of <see cref="DepreciationRun"/> - one row per Asset the Run's Scope touched, snapshotting the
/// outcome, never recomputed after the Run completes (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Domain Model).
/// </summary>
public sealed class DepreciationRunLine : Entity<Guid>
{
    public Guid DepreciationRunId { get; private set; }

    public Guid FixedAssetId { get; private set; }

    public Guid DepreciationScheduleId { get; private set; }

    public Guid? DepreciationSchedulePeriodId { get; private set; }

    public decimal DepreciationAmount { get; private set; }

    public DepreciationRunLineOutcome Outcome { get; private set; }

    public string? SkipReason { get; private set; }

    public string? FailureReason { get; private set; }

    public Guid? VoucherId { get; private set; }

    private DepreciationRunLine()
    {
    }

    internal DepreciationRunLine(
        Guid depreciationRunId, Guid fixedAssetId, Guid depreciationScheduleId, Guid? depreciationSchedulePeriodId, decimal depreciationAmount,
        DepreciationRunLineOutcome outcome, string? skipReason, string? failureReason)
        : base(Guid.NewGuid())
    {
        DepreciationRunId = depreciationRunId;
        FixedAssetId = fixedAssetId;
        DepreciationScheduleId = depreciationScheduleId;
        DepreciationSchedulePeriodId = depreciationSchedulePeriodId;
        DepreciationAmount = depreciationAmount;
        Outcome = outcome;
        SkipReason = skipReason;
        FailureReason = failureReason;
    }

    /// <summary>Every Posted line of one Run shares exactly one Voucher (Domain Model) - called only by the
    /// owning DepreciationRun.MarkLinePosted.</summary>
    internal void MarkPosted(Guid voucherId, Guid depreciationSchedulePeriodId)
    {
        Outcome = DepreciationRunLineOutcome.Posted;
        VoucherId = voucherId;
        DepreciationSchedulePeriodId = depreciationSchedulePeriodId;
    }

    /// <summary>e.g. the resolved FiscalPeriod closed between Preview and Post, or the Asset was Disposed in
    /// the interim (FIXED_ASSET_NOT_IN_SERVICE) - per-Asset failure isolation, the whole Run's remaining
    /// Eligible lines still post normally (Risk).</summary>
    internal void MarkFailed(string reason) => (Outcome, FailureReason) = (DepreciationRunLineOutcome.Failed, reason);
}
