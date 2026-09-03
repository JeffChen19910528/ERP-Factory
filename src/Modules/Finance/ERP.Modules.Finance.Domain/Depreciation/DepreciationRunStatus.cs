namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Draft (Preview) -> PendingApproval -> Posted/Rejected; Posted -> Reversed
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle).</summary>
public enum DepreciationRunStatus
{
    Draft = 0,
    PendingApproval = 1,
    Posted = 2,
    Rejected = 3,
    Reversed = 4
}
