namespace ERP.Modules.WarehouseManagement.Domain.Waves;

/// <summary>Create-time input for one Wave membership row. Always resolved by the Application layer - the
/// exact same PickListId/ShipmentId pair regardless of whether the caller supplied the PickListId list
/// (Manual Wave Generation) or GenerateWaveCommandHandler selected it itself (Automatic Wave Generation) -
/// mirrors PickListLineInput's identical "always derived, never hand-typed beyond identifiers" intent
/// (Business Rule 2, docs/specifications/usecases/warehouse/WavePicking.md).</summary>
public sealed record WaveLineInput(Guid PickListId, Guid ShipmentId);
