namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>
/// One resolved calendar slot (a FiscalPeriod reference plus its own date range) that
/// <see cref="DepreciationSchedule.Create"/> consumes to generate one <see cref="DepreciationSchedulePeriod"/>.
/// Resolving FiscalPeriodId per calendar date is a repository-backed lookup (IFiscalYearRepository) that this
/// Domain layer never performs itself (mirrors FixedAsset's own "FiscalPeriod validation is the Application
/// layer's own responsibility" convention) - the Application-layer command handler resolves one slot per
/// period before calling Create, and a single slot (the first Depreciation-Start-Date period) for Units of
/// Production's own open-ended placeholder.
/// </summary>
public sealed record DepreciationPeriodCalendarSlot(Guid FiscalPeriodId, DateOnly PeriodStartDate, DateOnly? PeriodEndDate);
