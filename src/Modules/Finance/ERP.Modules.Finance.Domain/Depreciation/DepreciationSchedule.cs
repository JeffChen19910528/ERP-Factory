using ERP.Modules.Finance.Domain.Depreciation.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// Aggregate Root. Company-owned, header + owned <see cref="DepreciationSchedulePeriod"/>[] - the asset's own
/// depreciation configuration plus every calculated period (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Domain Model). Depreciation Schedule never updates General Ledger directly -
/// MarkPeriodPosted/MarkPeriodReversed only ever store a VoucherId reference, the real accounting Voucher is
/// created and Posted by DepreciationPostingService (Application layer) exclusively through
/// CreateVoucherCommand/VoucherPostingService.PostAsync (Business Rule 10). AssetCategory Account
/// configuration/Active validation, FixedAsset InService/Capitalized validation, one-Active-Schedule-per-Asset
/// validation, and FiscalPeriod.Status == Open validation are all the Application layer's own responsibility -
/// this Domain layer never touches any repository.
///
/// <see cref="AccumulatedDepreciation"/>/<see cref="NetBookValue"/> are computed properties, never persisted
/// columns (Domain Model) - re-summed from the owned Periods on every read, the "do not persist duplicated
/// derived values" rule applied literally to a value cheaply re-summed from a handful of owned rows.
/// <see cref="DepreciationEndDate"/> is the one deliberate exception, persisted for audit/history/performance
/// per the spec's own justification.
/// </summary>
public sealed class DepreciationSchedule : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<DepreciationSchedulePeriod> _periods = [];

    public Guid FixedAssetId { get; private set; }

    public Guid AssetCategoryId { get; private set; }

    public DepreciationMethod Method { get; private set; }

    public decimal DepreciableBase { get; private set; }

    public decimal ResidualValue { get; private set; }

    public int? UsefulLifeMonths { get; private set; }

    /// <summary>Set only for DecliningBalance (caller-supplied). Left null for DoubleDecliningBalance - its
    /// effective rate is always recomputed from UsefulLifeMonths (2 / UsefulLifeYears), never stored, so it
    /// can never drift from the method's own fixed definition.</summary>
    public decimal? DepreciationRate { get; private set; }

    public decimal? TotalProductionUnits { get; private set; }

    public DateOnly DepreciationStartDate { get; private set; }

    /// <summary>Nullable for UnitsOfProduction, whose end is production-driven, not date-driven (Domain Model).</summary>
    public DateOnly? DepreciationEndDate { get; private set; }

    public DepreciationFrequency Frequency { get; private set; }

    public DepreciationScheduleStatus Status { get; private set; }

    public IReadOnlyCollection<DepreciationSchedulePeriod> Periods => _periods.AsReadOnly();

    /// <summary>Periods.Where(Posted or Adjusted).Sum(Amount) - never stored (Domain Model).</summary>
    public decimal AccumulatedDepreciation =>
        _periods.Where(p => p.Status is DepreciationSchedulePeriodStatus.Posted or DepreciationSchedulePeriodStatus.Adjusted)
            .Sum(p => p.DepreciationAmount);

    public decimal NetBookValue => DepreciableBase - AccumulatedDepreciation;

    private DepreciationSchedule()
    {
    }

    private DepreciationSchedule(
        Guid id, Guid tenantId, Guid companyId, Guid fixedAssetId, Guid assetCategoryId, DepreciationMethod method, decimal depreciableBase,
        decimal residualValue, int? usefulLifeMonths, decimal? depreciationRate, decimal? totalProductionUnits, DateOnly depreciationStartDate,
        DateOnly? depreciationEndDate, DepreciationFrequency frequency, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        FixedAssetId = fixedAssetId;
        AssetCategoryId = assetCategoryId;
        Method = method;
        DepreciableBase = depreciableBase;
        ResidualValue = residualValue;
        UsefulLifeMonths = usefulLifeMonths;
        DepreciationRate = depreciationRate;
        TotalProductionUnits = totalProductionUnits;
        DepreciationStartDate = depreciationStartDate;
        DepreciationEndDate = depreciationEndDate;
        Frequency = frequency;
        Status = DepreciationScheduleStatus.Active;
        MarkCreated(createdBy);
    }

    /// <summary>Validates every Edge Case/Business Rule this Domain layer itself owns (residual value,
    /// useful life, rate requirements, start-vs-capitalization date) and generates every
    /// DepreciationSchedulePeriod up front for time-based Methods, or a single open-ended placeholder for
    /// UnitsOfProduction (Lifecycle - Create Schedule). One-Active-Schedule-per-Asset
    /// (DEPRECIATION_SCHEDULE_ALREADY_EXISTS), AssetCategory account configuration
    /// (DEPRECIATION_ACCOUNTS_NOT_CONFIGURED), and FixedAsset Capitalized/InService checks
    /// (FIXED_ASSET_NOT_CAPITALIZED/FIXED_ASSET_NOT_IN_SERVICE) are the Application layer's own responsibility
    /// - this factory never touches a repository.</summary>
    public static DepreciationSchedule Create(
        Guid tenantId, Guid companyId, Guid fixedAssetId, Guid assetCategoryId, DepreciationMethod method, decimal depreciableBase,
        decimal residualValue, int? usefulLifeMonths, decimal? depreciationRate, decimal? totalProductionUnits, DateOnly depreciationStartDate,
        DateOnly assetCapitalizationDate, DepreciationFrequency frequency, IReadOnlyList<DepreciationPeriodCalendarSlot> calendarSlots,
        Guid createdBy)
    {
        if (fixedAssetId == Guid.Empty)
        {
            throw new DomainException("DEPRECIATION_FIXED_ASSET_REQUIRED", "A Fixed Asset is required.");
        }

        if (assetCategoryId == Guid.Empty)
        {
            throw new DomainException("DEPRECIATION_ASSET_CATEGORY_REQUIRED", "An Asset Category is required.");
        }

        if (depreciableBase <= 0)
        {
            throw new DomainException("DEPRECIATION_RESIDUAL_VALUE_INVALID", "Depreciable Base must be positive.");
        }

        if (residualValue < 0 || residualValue >= depreciableBase)
        {
            throw new DomainException(
                "DEPRECIATION_RESIDUAL_VALUE_INVALID", "Residual Value must be zero or positive and less than the Depreciable Base.");
        }

        if (depreciationStartDate < assetCapitalizationDate)
        {
            throw new DomainException(
                "DEPRECIATION_START_BEFORE_CAPITALIZATION", "The Depreciation Start Date cannot be before the Asset's own Capitalization Date.");
        }

        if (calendarSlots.Count == 0)
        {
            throw new DomainException("DEPRECIATION_SCHEDULE_PERIODS_REQUIRED", "At least one calendar period slot is required to generate a Schedule.");
        }

        decimal effectiveRate = 0m;
        decimal? storedRate = depreciationRate;

        if (method is DepreciationMethod.StraightLine or DepreciationMethod.DecliningBalance or DepreciationMethod.DoubleDecliningBalance)
        {
            if (usefulLifeMonths is null or <= 0)
            {
                throw new DomainException("DEPRECIATION_USEFUL_LIFE_REQUIRED", "Useful Life Months is required and must be positive for this Method.");
            }
        }

        switch (method)
        {
            case DepreciationMethod.DecliningBalance:
                if (depreciationRate is null or <= 0)
                {
                    throw new DomainException("DEPRECIATION_RATE_REQUIRED", "A Depreciation Rate is required for Declining Balance.");
                }

                effectiveRate = depreciationRate.Value;
                break;

            case DepreciationMethod.DoubleDecliningBalance:
                if (depreciationRate.HasValue)
                {
                    throw new DomainException(
                        "DEPRECIATION_RATE_NOT_ALLOWED_FOR_DDB",
                        "A caller-supplied Depreciation Rate is not allowed for Double Declining Balance - it is always 2/UsefulLifeYears.");
                }

                effectiveRate = DepreciationCalculationService.DoubleDecliningRate(usefulLifeMonths!.Value);
                storedRate = null;
                break;

            case DepreciationMethod.UnitsOfProduction:
                if (totalProductionUnits is null or <= 0)
                {
                    throw new DomainException(
                        "DEPRECIATION_TOTAL_UNITS_REQUIRED", "Total Production Units is required and must be positive for Units of Production.");
                }

                break;
        }

        DateOnly? depreciationEndDate = method == DepreciationMethod.UnitsOfProduction ? null : calendarSlots[^1].PeriodEndDate;

        var schedule = new DepreciationSchedule(
            Guid.NewGuid(), tenantId, companyId, fixedAssetId, assetCategoryId, method, depreciableBase, residualValue, usefulLifeMonths,
            storedRate, totalProductionUnits, depreciationStartDate, depreciationEndDate, frequency, createdBy);

        schedule.GeneratePeriods(effectiveRate, calendarSlots);

        schedule.RaiseDomainEvent(new DepreciationScheduleCreated(schedule.Id, tenantId, companyId, fixedAssetId, method));

        return schedule;
    }

    /// <summary>Time-based Methods: one period per calendar slot, the calculation engine's own raw amount per
    /// period, the FINAL period overridden to the exact remaining remainder so the total sums exactly to
    /// DepreciableBase - ResidualValue (Calculation Engine, Rounding). UnitsOfProduction: a single open-ended
    /// placeholder (Lifecycle - Create Schedule).</summary>
    private void GeneratePeriods(decimal effectiveRate, IReadOnlyList<DepreciationPeriodCalendarSlot> calendarSlots)
    {
        if (Method == DepreciationMethod.UnitsOfProduction)
        {
            var slot = calendarSlots[0];
            _periods.Add(new DepreciationSchedulePeriod(
                Id, 1, slot.FiscalPeriodId, slot.PeriodStartDate, slot.PeriodEndDate, 0m, 0m, DepreciableBase, null, isAdjustment: false));
            return;
        }

        var totalDepreciable = DepreciableBase - ResidualValue;
        var netBookValue = DepreciableBase;
        var accumulated = 0m;
        var count = calendarSlots.Count;

        for (var i = 0; i < count; i++)
        {
            var slot = calendarSlots[i];
            var isLast = i == count - 1;
            decimal amount;

            if (isLast)
            {
                amount = DepreciationCalculationService.Round(totalDepreciable - accumulated);
                if (amount < 0)
                {
                    amount = 0m;
                }
            }
            else
            {
                amount = Method switch
                {
                    DepreciationMethod.StraightLine => DepreciationCalculationService.StraightLineAmount(DepreciableBase, ResidualValue, count),
                    DepreciationMethod.DecliningBalance or DepreciationMethod.DoubleDecliningBalance =>
                        DepreciationCalculationService.DecliningBalanceAmount(netBookValue, effectiveRate, Frequency, totalDepreciable - accumulated),
                    _ => 0m
                };
            }

            accumulated += amount;
            netBookValue -= amount;

            _periods.Add(new DepreciationSchedulePeriod(
                Id, i + 1, slot.FiscalPeriodId, slot.PeriodStartDate, slot.PeriodEndDate, amount, accumulated, DepreciableBase - accumulated,
                null, isAdjustment: false));
        }
    }

    /// <summary>Business Rule 8: excluded from every future Run's eligibility scan; already-Posted periods
    /// remain untouched, fully queryable history.</summary>
    public void Suspend(Guid actorId)
    {
        if (Status != DepreciationScheduleStatus.Active)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_SCHEDULE_INVALID_TRANSITION", "Only an Active Depreciation Schedule can be Suspended.");
        }

        Status = DepreciationScheduleStatus.Suspended;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationScheduleSuspended(Id));
    }

    /// <summary>Never happens automatically - a Disposed/Retired Asset is terminal itself (Lifecycle).</summary>
    public void Resume(Guid actorId)
    {
        if (Status != DepreciationScheduleStatus.Suspended)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_SCHEDULE_INVALID_TRANSITION", "Only a Suspended Depreciation Schedule can be Resumed.");
        }

        Status = DepreciationScheduleStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationScheduleResumed(Id));
    }

    /// <summary>Business Rule 5/6: the Scheduled period targeted by a Run's Post outcome becomes Posted (or
    /// Adjusted, if it was itself an Adjustment-created row) - re-validates DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE
    /// defensively even though the calculation engine already capped it at generation time. For
    /// UnitsOfProduction, appends the next open-ended placeholder period unless Residual Value has now been
    /// reached.</summary>
    public void MarkPeriodPosted(
        Guid periodId, Guid depreciationRunId, Guid voucherId, Guid actorId, decimal? actualUnitsProduced = null, decimal? overrideAmount = null)
    {
        var period = _periods.FirstOrDefault(p => p.Id == periodId)
            ?? throw new EntityNotFoundException("DepreciationSchedulePeriod", periodId);

        if (period.Status != DepreciationSchedulePeriodStatus.Scheduled)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_PERIOD_ALREADY_POSTED", "This Depreciation Schedule Period has already been Posted.");
        }

        var amount = overrideAmount ?? period.DepreciationAmount;
        var accumulatedBefore = AccumulatedDepreciation;
        var remaining = (DepreciableBase - ResidualValue) - accumulatedBefore;

        if (amount > remaining)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE", "Posting this Period would exceed the Schedule's own Depreciable Base.");
        }

        var accumulatedAfter = accumulatedBefore + amount;
        period.Post(amount, accumulatedAfter, DepreciableBase - accumulatedAfter, actualUnitsProduced, depreciationRunId, voucherId);

        if (Method == DepreciationMethod.UnitsOfProduction && DepreciableBase - accumulatedAfter > ResidualValue)
        {
            var nextNumber = _periods.Max(p => p.PeriodNumber) + 1;
            _periods.Add(new DepreciationSchedulePeriod(
                Id, nextNumber, period.FiscalPeriodId, period.PeriodEndDate ?? period.PeriodStartDate, null, 0m, accumulatedAfter,
                DepreciableBase - accumulatedAfter, null, isAdjustment: false));
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationSchedulePeriodPosted(Id, period.Id, depreciationRunId, voucherId, amount));

        RecalculateStatus(actorId);
    }

    /// <summary>Business Rule 5: reversing a Posted or Adjusted period creates the real accounting reversal
    /// (Application layer, via ReverseVoucherCommand) - this Domain method only flips the period's own Status;
    /// AccumulatedDepreciation recomputes automatically since it is a computed property.</summary>
    public void MarkPeriodReversed(Guid periodId, Guid actorId)
    {
        var period = _periods.FirstOrDefault(p => p.Id == periodId)
            ?? throw new EntityNotFoundException("DepreciationSchedulePeriod", periodId);

        if (period.Status is not (DepreciationSchedulePeriodStatus.Posted or DepreciationSchedulePeriodStatus.Adjusted))
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_PERIOD_POSTED_IMMUTABLE", "Only a Posted or Adjusted Depreciation Schedule Period can be Reversed.");
        }

        period.Reverse();
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationSchedulePeriodReversed(Id, period.Id));

        RecalculateStatus(actorId);
    }

    /// <summary>Not a parallel posting mechanism - appends one new Scheduled period continuing the sequence,
    /// which then flows through the exact same Run/Post pipeline as an ordinary calculated period (Domain
    /// Model, "Depreciation Adjustment"). DEVIATION: accepts fiscalPeriodId/periodStartDate/periodEndDate in
    /// addition to the spec's own literal (amount, reason, actorId) signature - a valid owned
    /// DepreciationSchedulePeriod cannot be constructed without a resolved FiscalPeriod/date range, which only
    /// the Application layer (via IFiscalYearRepository) can resolve; Domain never touches a repository.</summary>
    public Guid AddAdjustmentPeriod(
        Guid fiscalPeriodId, DateOnly periodStartDate, DateOnly? periodEndDate, decimal amount, string reason, Guid actorId)
    {
        if (Status is not (DepreciationScheduleStatus.Active or DepreciationScheduleStatus.FullyDepreciated))
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_SCHEDULE_INVALID_TRANSITION", "An Adjustment can only be added to an Active or Fully Depreciated Depreciation Schedule.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("DEPRECIATION_ADJUSTMENT_REASON_REQUIRED", "An Adjustment Reason is required.");
        }

        var remaining = (DepreciableBase - ResidualValue) - AccumulatedDepreciation;
        if (amount > remaining)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE", "This Adjustment would exceed the Schedule's own Depreciable Base.");
        }

        var nextNumber = _periods.Count == 0 ? 1 : _periods.Max(p => p.PeriodNumber) + 1;
        var period = new DepreciationSchedulePeriod(
            Id, nextNumber, fiscalPeriodId, periodStartDate, periodEndDate, amount, AccumulatedDepreciation + amount, NetBookValue - amount,
            null, isAdjustment: true, reason.Trim());
        _periods.Add(period);

        MarkUpdated(actorId);
        RaiseDomainEvent(new DepreciationScheduleAdjustmentAdded(Id, period.Id, amount, reason.Trim()));

        return period.Id;
    }

    /// <summary>Active -> FullyDepreciated when NetBookValue == ResidualValue (terminal, unless a later
    /// Reversal drops it back below - Lifecycle, Risk). Never overrides Suspended/Superseded.</summary>
    private void RecalculateStatus(Guid actorId)
    {
        if (Status is DepreciationScheduleStatus.Suspended or DepreciationScheduleStatus.Superseded)
        {
            return;
        }

        var isFullyDepreciated = NetBookValue <= ResidualValue && AccumulatedDepreciation > 0;

        if (isFullyDepreciated && Status != DepreciationScheduleStatus.FullyDepreciated)
        {
            Status = DepreciationScheduleStatus.FullyDepreciated;
            MarkUpdated(actorId);
            RaiseDomainEvent(new DepreciationScheduleFullyDepreciated(Id));
        }
        else if (!isFullyDepreciated && Status == DepreciationScheduleStatus.FullyDepreciated)
        {
            Status = DepreciationScheduleStatus.Active;
            MarkUpdated(actorId);
        }
    }
}
