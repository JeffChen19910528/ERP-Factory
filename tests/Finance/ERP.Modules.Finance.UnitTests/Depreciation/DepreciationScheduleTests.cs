using ERP.Modules.Finance.Domain.Depreciation;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Depreciation;

/// <summary>
/// Domain aggregate unit tests for <see cref="DepreciationSchedule"/> - mirrors FixedAssetTests' own pattern
/// (Create guards, transition guards, error-code assertions). AssetCategory account configuration, one-Active-
/// Schedule-per-Asset, and FixedAsset Capitalized/InService checks are the Application layer's own
/// responsibility (see the aggregate's own class/method doc comments) and are not exercised here.
/// </summary>
public class DepreciationScheduleTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FixedAssetId = Guid.NewGuid();
    private static readonly Guid AssetCategoryId = Guid.NewGuid();
    private static readonly DateOnly CapitalizationDate = new(2026, 1, 1);
    private static readonly DateOnly StartDate = new(2026, 1, 1);

    private static IReadOnlyList<DepreciationPeriodCalendarSlot> MonthlySlots(int count, DateOnly? start = null)
    {
        var startDate = start ?? StartDate;
        var slots = new List<DepreciationPeriodCalendarSlot>();
        for (var i = 0; i < count; i++)
        {
            var periodStart = startDate.AddMonths(i);
            var periodEnd = startDate.AddMonths(i + 1).AddDays(-1);
            slots.Add(new DepreciationPeriodCalendarSlot(Guid.NewGuid(), periodStart, periodEnd));
        }

        return slots;
    }

    private static DepreciationSchedule CreateStraightLine(
        decimal depreciableBase = 36_000m, decimal residualValue = 0m, int usefulLifeMonths = 36, int? slotCount = null) =>
        DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, depreciableBase, residualValue,
            usefulLifeMonths, null, null, StartDate, CapitalizationDate, DepreciationFrequency.Monthly,
            MonthlySlots(slotCount ?? usefulLifeMonths), ActorId);

    private static DepreciationSchedule CreateDecliningBalance(
        decimal depreciableBase = 10_000m, decimal residualValue = 0m, int usefulLifeMonths = 60, decimal rate = 0.4m, int? slotCount = null) =>
        DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.DecliningBalance, depreciableBase, residualValue,
            usefulLifeMonths, rate, null, StartDate, CapitalizationDate, DepreciationFrequency.Annually,
            MonthlySlots(slotCount ?? 5, StartDate), ActorId);

    private static DepreciationSchedule CreateDoubleDecliningBalance(
        decimal depreciableBase = 10_000m, decimal residualValue = 0m, int usefulLifeMonths = 60, int? slotCount = null) =>
        DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.DoubleDecliningBalance, depreciableBase, residualValue,
            usefulLifeMonths, null, null, StartDate, CapitalizationDate, DepreciationFrequency.Annually,
            MonthlySlots(slotCount ?? 5, StartDate), ActorId);

    private static DepreciationSchedule CreateUnitsOfProduction(
        decimal depreciableBase = 10_000m, decimal residualValue = 0m, decimal totalUnits = 1_000m) =>
        DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.UnitsOfProduction, depreciableBase, residualValue,
            null, null, totalUnits, StartDate, CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(1), ActorId);

    // ---------- Create guards ----------

    [Fact]
    public void Create_Should_Throw_When_FixedAssetIdEmpty()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, Guid.Empty, AssetCategoryId, DepreciationMethod.StraightLine, 36_000m, 0m, 36, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(36), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_FIXED_ASSET_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AssetCategoryIdEmpty()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, Guid.Empty, DepreciationMethod.StraightLine, 36_000m, 0m, 36, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(36), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_ASSET_CATEGORY_REQUIRED");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Throw_When_DepreciableBaseNotPositive(decimal depreciableBase)
    {
        var act = () => CreateStraightLine(depreciableBase: depreciableBase);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RESIDUAL_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_ResidualValueNegative()
    {
        var act = () => CreateStraightLine(residualValue: -1m);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RESIDUAL_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_ResidualValueEqualsOrExceedsDepreciableBase()
    {
        var act = () => CreateStraightLine(depreciableBase: 10_000m, residualValue: 10_000m);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RESIDUAL_VALUE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_StartDateBeforeCapitalizationDate()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 36_000m, 0m, 36, null, null,
            CapitalizationDate.AddDays(-1), CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(36), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_START_BEFORE_CAPITALIZATION");
    }

    [Fact]
    public void Create_Should_Throw_When_CalendarSlotsEmpty()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 36_000m, 0m, 36, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Monthly, [], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_SCHEDULE_PERIODS_REQUIRED");
    }

    [Theory]
    [InlineData(DepreciationMethod.StraightLine)]
    [InlineData(DepreciationMethod.DecliningBalance)]
    [InlineData(DepreciationMethod.DoubleDecliningBalance)]
    public void Create_Should_Throw_When_UsefulLifeMissing_ForTimeBasedMethods(DepreciationMethod method)
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, method, 36_000m, 0m, null, method == DepreciationMethod.DecliningBalance ? 0.2m : null,
            null, StartDate, CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_USEFUL_LIFE_REQUIRED");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Throw_When_UsefulLifeMonthsNotPositive(int usefulLifeMonths)
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 36_000m, 0m, usefulLifeMonths, null, null,
            StartDate, CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(12), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_USEFUL_LIFE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_DecliningBalance_RateMissing()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.DecliningBalance, 10_000m, 0m, 60, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Annually, MonthlySlots(5), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RATE_REQUIRED");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.1)]
    public void Create_Should_Throw_When_DecliningBalance_RateNotPositive(decimal rate)
    {
        var act = () => CreateDecliningBalance(rate: rate);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RATE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_DoubleDecliningBalance_RateSuppliedByCaller()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.DoubleDecliningBalance, 10_000m, 0m, 60, 0.4m, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Annually, MonthlySlots(5), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_RATE_NOT_ALLOWED_FOR_DDB");
    }

    [Fact]
    public void Create_Should_Throw_When_UnitsOfProduction_TotalUnitsMissing()
    {
        var act = () => DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.UnitsOfProduction, 10_000m, 0m, null, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Monthly, MonthlySlots(1), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_TOTAL_UNITS_REQUIRED");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Should_Throw_When_UnitsOfProduction_TotalUnitsNotPositive(decimal totalUnits)
    {
        var act = () => CreateUnitsOfProduction(totalUnits: totalUnits);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_TOTAL_UNITS_REQUIRED");
    }

    // ---------- Period generation correctness ----------

    [Fact]
    public void Create_StraightLine_Should_Generate_ExactPeriodCount_Matching_UsefulLifeMonths()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);

        schedule.Periods.Should().HaveCount(36);
        schedule.Status.Should().Be(DepreciationScheduleStatus.Active);
    }

    [Fact]
    public void Create_StraightLine_Should_Generate_EqualAmounts_SummingExactlyToDepreciableBase()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);

        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();
        periods.Take(35).Should().OnlyContain(p => p.DepreciationAmount == 1_000m);
        periods.Sum(p => p.DepreciationAmount).Should().Be(36_000m);
    }

    [Fact]
    public void Create_StraightLine_Should_AbsorbRoundingRemainder_InFinalPeriod()
    {
        // 10 periods dividing 1000 does not divide evenly by odd totals but let's use a non-exact division:
        // 1000/3 = 333.33 recurring - the final period absorbs the remainder so total sums exactly.
        var schedule = CreateStraightLine(depreciableBase: 1_000m, residualValue: 0m, usefulLifeMonths: 3);

        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();
        periods.Should().HaveCount(3);
        periods[0].DepreciationAmount.Should().Be(333.33m);
        periods[1].DepreciationAmount.Should().Be(333.33m);
        periods[2].DepreciationAmount.Should().Be(333.34m);
        periods.Sum(p => p.DepreciationAmount).Should().Be(1_000m);
    }

    [Fact]
    public void Create_StraightLine_Should_RespectResidualValue()
    {
        var schedule = CreateStraightLine(depreciableBase: 10_000m, residualValue: 1_000m, usefulLifeMonths: 9);

        schedule.Periods.Sum(p => p.DepreciationAmount).Should().Be(9_000m);
        schedule.NetBookValue.Should().Be(10_000m); // nothing Posted yet
    }

    [Fact]
    public void Create_Should_Set_DepreciationEndDate_ToLastCalendarSlotEndDate_ForTimeBasedMethods()
    {
        var slots = MonthlySlots(3);
        var schedule = DepreciationSchedule.Create(
            TenantId, CompanyId, FixedAssetId, AssetCategoryId, DepreciationMethod.StraightLine, 3_000m, 0m, 3, null, null, StartDate,
            CapitalizationDate, DepreciationFrequency.Monthly, slots, ActorId);

        schedule.DepreciationEndDate.Should().Be(slots[^1].PeriodEndDate);
    }

    [Fact]
    public void Create_DecliningBalance_Should_Generate_DecreasingAmounts_And_CapFinalPeriod()
    {
        // 10,000 base, 0 residual, 5 annual periods, 40% rate.
        var schedule = CreateDecliningBalance(depreciableBase: 10_000m, residualValue: 0m, usefulLifeMonths: 60, rate: 0.4m, slotCount: 5);

        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();
        periods.Should().HaveCount(5);
        periods[0].DepreciationAmount.Should().Be(4_000m); // 10000 * 0.4
        periods[1].DepreciationAmount.Should().Be(2_400m); // 6000 * 0.4
        periods[2].DepreciationAmount.Should().Be(1_440m); // 3600 * 0.4
        periods[3].DepreciationAmount.Should().Be(864.00m); // 2160 * 0.4

        // Final period is the plug reaching exactly base - residual, not the raw formula result.
        var sumOfFirstFour = periods.Take(4).Sum(p => p.DepreciationAmount);
        periods[4].DepreciationAmount.Should().Be(10_000m - sumOfFirstFour);
        periods.Sum(p => p.DepreciationAmount).Should().Be(10_000m);
    }

    [Fact]
    public void Create_DoubleDecliningBalance_Should_UseFixedRate_Not_CallerSupplied()
    {
        var schedule = CreateDoubleDecliningBalance(depreciableBase: 10_000m, residualValue: 0m, usefulLifeMonths: 60, slotCount: 5);

        schedule.DepreciationRate.Should().BeNull(); // never stored for DDB - always recomputed
        schedule.Periods.OrderBy(p => p.PeriodNumber).First().DepreciationAmount.Should().Be(4_000m); // 10000 * (2/5)
    }

    [Fact]
    public void Create_DoubleDecliningBalance_Should_TerminateExactlyAtResidualValue_NeverAsymptotic()
    {
        var schedule = CreateDoubleDecliningBalance(depreciableBase: 10_000m, residualValue: 1_000m, usefulLifeMonths: 60, slotCount: 5);

        schedule.Periods.Sum(p => p.DepreciationAmount).Should().Be(9_000m);
    }

    [Fact]
    public void Create_UnitsOfProduction_Should_Generate_SingleOpenEndedPlaceholderPeriod()
    {
        var schedule = CreateUnitsOfProduction(depreciableBase: 10_000m, residualValue: 0m, totalUnits: 1_000m);

        schedule.Periods.Should().ContainSingle();
        var period = schedule.Periods.Single();
        period.DepreciationAmount.Should().Be(0m);
        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Scheduled);
        schedule.DepreciationEndDate.Should().BeNull();
    }

    // ---------- Suspend / Resume ----------

    [Fact]
    public void Suspend_Should_Transition_ActiveToSuspended()
    {
        var schedule = CreateStraightLine();

        schedule.Suspend(ActorId);

        schedule.Status.Should().Be(DepreciationScheduleStatus.Suspended);
    }

    [Fact]
    public void Suspend_Should_Throw_When_NotActive()
    {
        var schedule = CreateStraightLine();
        schedule.Suspend(ActorId);

        var act = () => schedule.Suspend(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_SCHEDULE_INVALID_TRANSITION");
    }

    [Fact]
    public void Resume_Should_Transition_SuspendedToActive()
    {
        var schedule = CreateStraightLine();
        schedule.Suspend(ActorId);

        schedule.Resume(ActorId);

        schedule.Status.Should().Be(DepreciationScheduleStatus.Active);
    }

    [Fact]
    public void Resume_Should_Throw_When_NotSuspended()
    {
        var schedule = CreateStraightLine();

        var act = () => schedule.Resume(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_SCHEDULE_INVALID_TRANSITION");
    }

    // ---------- MarkPeriodPosted ----------

    [Fact]
    public void MarkPeriodPosted_Should_Throw_When_PeriodNotFound()
    {
        var schedule = CreateStraightLine();

        var act = () => schedule.MarkPeriodPosted(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void MarkPeriodPosted_Should_Succeed_And_UpdatePeriodFields()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        var runId = Guid.NewGuid();
        var voucherId = Guid.NewGuid();

        schedule.MarkPeriodPosted(period.Id, runId, voucherId, ActorId);

        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Posted);
        period.DepreciationRunId.Should().Be(runId);
        period.VoucherId.Should().Be(voucherId);
        schedule.AccumulatedDepreciation.Should().Be(1_000m);
    }

    [Fact]
    public void MarkPeriodPosted_Should_Throw_DEPRECIATION_PERIOD_ALREADY_POSTED_When_PostedTwice()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        var act = () => schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_PERIOD_ALREADY_POSTED");
    }

    [Fact]
    public void MarkPeriodPosted_Should_Throw_DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE_When_OverrideAmountExceedsRemaining()
    {
        var schedule = CreateStraightLine(depreciableBase: 1_000m, residualValue: 0m, usefulLifeMonths: 1);
        var period = schedule.Periods.Single();

        var act = () => schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId, overrideAmount: 1_500m);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE");
    }

    [Fact]
    public void MarkPeriodPosted_UnitsOfProduction_Should_AppendNextPlaceholderPeriod_When_NotYetFullyDepreciated()
    {
        var schedule = CreateUnitsOfProduction(depreciableBase: 10_000m, residualValue: 0m, totalUnits: 1_000m);
        var period = schedule.Periods.Single();

        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId, actualUnitsProduced: 100m, overrideAmount: 1_000m);

        schedule.Periods.Should().HaveCount(2);
        var nextPlaceholder = schedule.Periods.OrderBy(p => p.PeriodNumber).Last();
        nextPlaceholder.Status.Should().Be(DepreciationSchedulePeriodStatus.Scheduled);
        nextPlaceholder.DepreciationAmount.Should().Be(0m);
        nextPlaceholder.PeriodEndDate.Should().BeNull(); // open-ended - production-driven, not date-driven
    }

    [Fact]
    public void MarkPeriodPosted_UnitsOfProduction_Should_NotAppendPlaceholder_When_FullyDepreciated()
    {
        var schedule = CreateUnitsOfProduction(depreciableBase: 1_000m, residualValue: 0m, totalUnits: 1_000m);
        var period = schedule.Periods.Single();

        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId, actualUnitsProduced: 1_000m, overrideAmount: 1_000m);

        schedule.Periods.Should().ContainSingle();
        schedule.Status.Should().Be(DepreciationScheduleStatus.FullyDepreciated);
    }

    // ---------- RecalculateStatus (Active <-> FullyDepreciated) ----------

    [Fact]
    public void MarkPeriodPosted_Should_TransitionScheduleToFullyDepreciated_When_LastPeriodPosted()
    {
        var schedule = CreateStraightLine(depreciableBase: 2_000m, residualValue: 0m, usefulLifeMonths: 2);
        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();

        schedule.MarkPeriodPosted(periods[0].Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        schedule.Status.Should().Be(DepreciationScheduleStatus.Active);

        schedule.MarkPeriodPosted(periods[1].Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        schedule.Status.Should().Be(DepreciationScheduleStatus.FullyDepreciated);
        schedule.AccumulatedDepreciation.Should().Be(2_000m);
        schedule.NetBookValue.Should().Be(0m);
    }

    [Fact]
    public void MarkPeriodReversed_Should_RevertScheduleFromFullyDepreciatedToActive_When_DropsBelowFull()
    {
        var schedule = CreateStraightLine(depreciableBase: 2_000m, residualValue: 0m, usefulLifeMonths: 2);
        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();
        schedule.MarkPeriodPosted(periods[0].Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        schedule.MarkPeriodPosted(periods[1].Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        schedule.Status.Should().Be(DepreciationScheduleStatus.FullyDepreciated);

        schedule.MarkPeriodReversed(periods[1].Id, ActorId);

        schedule.Status.Should().Be(DepreciationScheduleStatus.Active);
        schedule.AccumulatedDepreciation.Should().Be(1_000m);
    }

    // ---------- MarkPeriodReversed ----------

    [Fact]
    public void MarkPeriodReversed_Should_Throw_When_PeriodNotFound()
    {
        var schedule = CreateStraightLine();

        var act = () => schedule.MarkPeriodReversed(Guid.NewGuid(), ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void MarkPeriodReversed_Should_Throw_DEPRECIATION_PERIOD_POSTED_IMMUTABLE_When_StillScheduled()
    {
        var schedule = CreateStraightLine();
        var period = schedule.Periods.First();

        var act = () => schedule.MarkPeriodReversed(period.Id, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_PERIOD_POSTED_IMMUTABLE");
    }

    [Fact]
    public void MarkPeriodReversed_Should_Succeed_And_DropAccumulatedDepreciation_ForPostedPeriod()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var period = schedule.Periods.OrderBy(p => p.PeriodNumber).First();
        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        schedule.MarkPeriodReversed(period.Id, ActorId);

        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Reversed);
        schedule.AccumulatedDepreciation.Should().Be(0m);
    }

    [Fact]
    public void MarkPeriodReversed_Should_Succeed_For_AdjustedPeriod()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var adjustmentPeriodId = schedule.AddAdjustmentPeriod(Guid.NewGuid(), StartDate, StartDate.AddMonths(1).AddDays(-1), 500m, "correction", ActorId);
        var period = schedule.Periods.Single(p => p.Id == adjustmentPeriodId);
        schedule.MarkPeriodPosted(period.Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Adjusted);

        schedule.MarkPeriodReversed(period.Id, ActorId);

        period.Status.Should().Be(DepreciationSchedulePeriodStatus.Reversed);
    }

    // ---------- AddAdjustmentPeriod ----------

    [Fact]
    public void AddAdjustmentPeriod_Should_Throw_When_ReasonMissing()
    {
        var schedule = CreateStraightLine();

        var act = () => schedule.AddAdjustmentPeriod(Guid.NewGuid(), StartDate, null, 100m, " ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "DEPRECIATION_ADJUSTMENT_REASON_REQUIRED");
    }

    [Fact]
    public void AddAdjustmentPeriod_Should_Throw_When_ExceedsDepreciableBase()
    {
        var schedule = CreateStraightLine(depreciableBase: 1_000m, residualValue: 0m, usefulLifeMonths: 1);

        var act = () => schedule.AddAdjustmentPeriod(Guid.NewGuid(), StartDate, null, 5_000m, "too much", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_EXCEEDS_DEPRECIABLE_BASE");
    }

    [Fact]
    public void AddAdjustmentPeriod_Should_Throw_When_ScheduleSuspended()
    {
        var schedule = CreateStraightLine();
        schedule.Suspend(ActorId);

        var act = () => schedule.AddAdjustmentPeriod(Guid.NewGuid(), StartDate, null, 100m, "reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPRECIATION_SCHEDULE_INVALID_TRANSITION");
    }

    [Fact]
    public void AddAdjustmentPeriod_Should_AppendScheduledPeriod_ContinuingTheSequence()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var lastPeriodNumber = schedule.Periods.Max(p => p.PeriodNumber);

        var periodId = schedule.AddAdjustmentPeriod(Guid.NewGuid(), StartDate, StartDate.AddMonths(1).AddDays(-1), 200m, "manual correction", ActorId);

        var adjustment = schedule.Periods.Single(p => p.Id == periodId);
        adjustment.PeriodNumber.Should().Be(lastPeriodNumber + 1);
        adjustment.IsAdjustment.Should().BeTrue();
        adjustment.AdjustmentReason.Should().Be("manual correction");
        adjustment.Status.Should().Be(DepreciationSchedulePeriodStatus.Scheduled);
        adjustment.DepreciationAmount.Should().Be(200m);
    }

    // ---------- Computed properties ----------

    [Fact]
    public void AccumulatedDepreciation_Should_Sum_Posted_And_Adjusted_Periods_Only()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);
        var periods = schedule.Periods.OrderBy(p => p.PeriodNumber).ToList();

        schedule.MarkPeriodPosted(periods[0].Id, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        // Only the first (Posted) period counts; the rest remain Scheduled.
        schedule.AccumulatedDepreciation.Should().Be(periods[0].DepreciationAmount);
        schedule.NetBookValue.Should().Be(36_000m - periods[0].DepreciationAmount);
    }

    [Fact]
    public void NetBookValue_Should_Equal_DepreciableBase_When_NothingPostedYet()
    {
        var schedule = CreateStraightLine(depreciableBase: 36_000m, residualValue: 0m, usefulLifeMonths: 36);

        schedule.NetBookValue.Should().Be(36_000m);
        schedule.AccumulatedDepreciation.Should().Be(0m);
    }
}
