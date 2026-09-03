namespace ERP.Modules.Finance.Domain.Depreciation;

public interface IDepreciationScheduleRepository
{
    Task<DepreciationSchedule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Backs both the one-Active-Schedule-per-Asset Create guard (DEPRECIATION_SCHEDULE_ALREADY_EXISTS)
    /// and the Disposal-netting IAccumulatedDepreciationQuery/DepreciationScheduleSuspensionService lookups -
    /// an Asset has at most one non-Superseded Schedule outstanding at a time.</summary>
    Task<DepreciationSchedule?> GetActiveByFixedAssetIdAsync(Guid fixedAssetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepreciationSchedule>> GetAllByFixedAssetIdAsync(Guid fixedAssetId, CancellationToken cancellationToken = default);

    /// <summary>Backs a Depreciation Run's own Preview/Create eligibility scan (Lifecycle - Preview a Run) -
    /// every non-terminal (Active or FullyDepreciated - never Suspended/Superseded, Business Rule 8) Schedule
    /// in the Company, optionally narrowed by AssetCategoryId or an explicit FixedAssetId list, the three
    /// mutually exclusive Scope modes (Domain Model).</summary>
    Task<IReadOnlyList<DepreciationSchedule>> GetEligibleForRunAsync(
        Guid companyId, Guid? assetCategoryId, IReadOnlyList<Guid>? explicitFixedAssetIds, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoPendingDepreciationRuns check, second
    /// half (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - true when any
    /// Active DepreciationSchedule has a Scheduled period whose own FiscalPeriodId equals
    /// <paramref name="fiscalPeriodId"/> and whose PeriodEndDate is on/before <paramref name="periodEndDate"/>
    /// (depreciation due but not yet run).</summary>
    Task<bool> HasDepreciationDueForPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly periodEndDate, CancellationToken cancellationToken = default);

    void Add(DepreciationSchedule schedule);

    void Update(DepreciationSchedule schedule);
}
