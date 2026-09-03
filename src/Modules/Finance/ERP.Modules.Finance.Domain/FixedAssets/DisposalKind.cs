namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>Declared by the caller at SubmitForDisposal time (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Lifecycle) - Retirement is structurally a Disposal with zero proceeds, not a
/// separate posting shape; the two differ only by which terminal Status/reason field the outcome handler
/// ultimately sets.</summary>
public enum DisposalKind
{
    Sale = 0,
    Retirement = 1
}
