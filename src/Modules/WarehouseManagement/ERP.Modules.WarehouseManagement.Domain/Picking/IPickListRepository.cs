namespace ERP.Modules.WarehouseManagement.Domain.Picking;

public interface IPickListRepository
{
    Task<PickList?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Enforces "one Pick List per Shipment" at Create time (Business Rule 2).</summary>
    Task<PickList?> GetByShipmentIdAsync(Guid shipmentId, CancellationToken cancellationToken = default);

    /// <summary>Resolves the owning PickList for a PickListLineId - needed because PickListLine is an owned
    /// child, not independently addressable. Used by PickRfScanConfirmationHandler, whose only correlation
    /// key (RfScanCommandDispatched.TargetEntityId) is the Line's own Id, not the header's.</summary>
    Task<PickList?> GetByLineIdAsync(Guid lineId, CancellationToken cancellationToken = default);

    /// <summary>Every Pending PickList in a Warehouse, for a Company - used by Wave Picking's own
    /// GenerateWaveCommandHandler (Automatic Wave Generation) to select eligible members (Business Rule 2,
    /// docs/specifications/usecases/warehouse/WavePicking.md). Read-only, mutates nothing; additive to this
    /// interface, does not change any existing Picking behavior.</summary>
    Task<IReadOnlyCollection<PickList>> GetPendingByWarehouseIdAsync(Guid companyId, Guid warehouseId, CancellationToken cancellationToken = default);

    void Add(PickList pickList);

    void Update(PickList pickList);
}
