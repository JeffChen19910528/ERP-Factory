namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>How often a DepreciationSchedulePeriod is generated/posted (docs/specifications/usecases/finance/
/// DepreciationManagement.md, Domain Model).</summary>
public enum DepreciationFrequency
{
    Monthly = 0,
    Quarterly = 1,
    Annually = 2
}
