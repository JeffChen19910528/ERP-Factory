namespace ERP.Modules.Finance.Domain.Depreciation;

/// <summary>Depreciation calculation methods supported by <see cref="DepreciationCalculationService"/>
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Calculation Engine). Not master data -
/// a fixed enum, per the spec's own "Out of Scope" section.</summary>
public enum DepreciationMethod
{
    StraightLine = 0,
    DecliningBalance = 1,
    DoubleDecliningBalance = 2,
    UnitsOfProduction = 3
}
