namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Eligible -> Posted / Skipped (SkipReason) / Failed (FailureReason) - docs/specifications/usecases/
/// finance/DepreciationManagement.md, Domain Model.</summary>
public enum DepreciationRunLineOutcome
{
    Eligible = 0,
    Posted = 1,
    Skipped = 2,
    Failed = 3
}
