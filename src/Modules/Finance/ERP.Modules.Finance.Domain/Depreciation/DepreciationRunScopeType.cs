namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>The three mutually exclusive DepreciationRun.Scope modes (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Domain Model).</summary>
public enum DepreciationRunScopeType
{
    AllEligibleAssets = 0,
    AssetCategory = 1,
    ExplicitAssets = 2
}
