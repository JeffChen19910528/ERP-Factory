namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Scheduled -> Posted -> Reversed; Posted -> Adjusted when the row itself is an Adjustment-created
/// period (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model, Business Rule 5/8).
/// Both Posted and Adjusted count toward DepreciationSchedule.AccumulatedDepreciation.</summary>
public enum DepreciationSchedulePeriodStatus
{
    Scheduled = 0,
    Posted = 1,
    Reversed = 2,
    Adjusted = 3
}
