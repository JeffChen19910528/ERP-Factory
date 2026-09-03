using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// Owned child of <see cref="DepreciationSchedule"/> - one row per calculated (or manually adjusted) period
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model). A Posted row is never
/// edited or deleted (Business Rule 5) - only Post/Reverse ever mutate it after generation.
///
/// DEVIATION: <see cref="PeriodEndDate"/> is nullable, not the spec's plain DateOnly - a Units of Production
/// Schedule's own placeholder period is "open-ended... production-driven, not date-driven" (Domain Model,
/// DepreciationEndDate) and has no knowable end date at generation time.
///
/// DEVIATION: <see cref="IsAdjustment"/> is an additive field, not in the spec's own field list - it is the
/// minimal, durable marker needed so <see cref="DepreciationSchedule.MarkPeriodPosted"/> can decide whether a
/// posted row's own Status becomes Posted or Adjusted (Domain Model: "Posted -> Adjusted (a following row
/// corrects it)"), since nothing else on this row distinguishes an Adjustment-created period from an
/// ordinarily-calculated one once both are equally Scheduled rows before posting.
/// </summary>
public sealed class DepreciationSchedulePeriod : Entity<Guid>
{
    public Guid DepreciationScheduleId { get; private set; }

    public int PeriodNumber { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PeriodStartDate { get; private set; }

    public DateOnly? PeriodEndDate { get; private set; }

    public decimal DepreciationAmount { get; private set; }

    public decimal AccumulatedDepreciationAsOf { get; private set; }

    public decimal NetBookValueAsOf { get; private set; }

    public decimal? ActualUnitsProduced { get; private set; }

    public DepreciationSchedulePeriodStatus Status { get; private set; }

    public Guid? DepreciationRunId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public bool IsAdjustment { get; private set; }

    public string? AdjustmentReason { get; private set; }

    private DepreciationSchedulePeriod()
    {
    }

    internal DepreciationSchedulePeriod(
        Guid depreciationScheduleId, int periodNumber, Guid fiscalPeriodId, DateOnly periodStartDate, DateOnly? periodEndDate,
        decimal depreciationAmount, decimal accumulatedDepreciationAsOf, decimal netBookValueAsOf, decimal? actualUnitsProduced,
        bool isAdjustment, string? adjustmentReason = null)
        : base(Guid.NewGuid())
    {
        DepreciationScheduleId = depreciationScheduleId;
        PeriodNumber = periodNumber;
        FiscalPeriodId = fiscalPeriodId;
        PeriodStartDate = periodStartDate;
        PeriodEndDate = periodEndDate;
        DepreciationAmount = depreciationAmount;
        AccumulatedDepreciationAsOf = accumulatedDepreciationAsOf;
        NetBookValueAsOf = netBookValueAsOf;
        ActualUnitsProduced = actualUnitsProduced;
        Status = DepreciationSchedulePeriodStatus.Scheduled;
        IsAdjustment = isAdjustment;
        AdjustmentReason = adjustmentReason;
    }

    /// <summary>Called only by the owning DepreciationSchedule.MarkPeriodPosted - never public, mirrors
    /// FixedAsset's own owned-history "internal setters, owner-only mutation" convention.</summary>
    internal void Post(decimal amount, decimal accumulatedDepreciationAsOf, decimal netBookValueAsOf, decimal? actualUnitsProduced, Guid runId, Guid voucherId)
    {
        DepreciationAmount = amount;
        AccumulatedDepreciationAsOf = accumulatedDepreciationAsOf;
        NetBookValueAsOf = netBookValueAsOf;
        if (actualUnitsProduced.HasValue)
        {
            ActualUnitsProduced = actualUnitsProduced;
        }

        DepreciationRunId = runId;
        VoucherId = voucherId;
        Status = IsAdjustment ? DepreciationSchedulePeriodStatus.Adjusted : DepreciationSchedulePeriodStatus.Posted;
    }

    /// <summary>Called only by the owning DepreciationSchedule.MarkPeriodReversed - the RunId/VoucherId
    /// references are kept for audit trail, never nulled out (Business Rule 5, "no hard delete").</summary>
    internal void Reverse() => Status = DepreciationSchedulePeriodStatus.Reversed;
}
