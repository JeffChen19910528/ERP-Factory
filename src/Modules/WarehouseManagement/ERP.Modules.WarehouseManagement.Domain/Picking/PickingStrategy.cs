namespace ERP.Modules.WarehouseManagement.Domain.Picking;

/// <summary>Immutable after Create - decides every derived Line's Suggested Bin at Create time (Business
/// Rule 3, docs/specifications/usecases/warehouse/Picking.md). Directed = IsDirected true on every Line (a
/// Bin mismatch flags an Exception); Manual = IsDirected false (SuggestedBinId left null, any confirmed Bin
/// is accepted).</summary>
public enum PickingStrategy
{
    Directed = 0,
    Manual = 1
}
