namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>A coarser classification than AssetCategory itself, one field on this same aggregate rather than
/// a fourth aggregate (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain Model -
/// AssetCategory).</summary>
public enum AssetClass
{
    Land = 0,
    Building = 1,
    Machinery = 2,
    Vehicle = 3,
    FurnitureAndFixture = 4,
    ComputerAndIT = 5,
    Intangible = 6,
    Other = 7
}
