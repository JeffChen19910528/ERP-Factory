using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.Waves;

/// <summary>
/// Owned child entity of Wave - a thin membership record only (Business Rule 1, docs/specifications/usecases/
/// warehouse/WavePicking.md). Carries PickListId (immutable, same-module reference, no navigation) and a
/// denormalized ShipmentId (copied at Create, for display without a join) - never any Product/Quantity/Bin/
/// Status field of its own, all of which remains exactly where Picking already put it, on PickListLine. No
/// Add/Remove-Pick-List-to-Wave command exists this sprint - membership is immutable after Create
/// (Business Rule 3).
/// </summary>
public sealed class WaveLine : Entity<Guid>
{
    public Guid PickListId { get; private set; }

    public Guid ShipmentId { get; private set; }

    private WaveLine()
    {
    }

    internal WaveLine(Guid pickListId, Guid shipmentId)
        : base(Guid.NewGuid())
    {
        if (pickListId == Guid.Empty)
        {
            throw new DomainException("WAVE_LINE_PICK_LIST_REQUIRED", "A member Pick List is required.");
        }

        if (shipmentId == Guid.Empty)
        {
            throw new DomainException("WAVE_LINE_SHIPMENT_REQUIRED", "A source Shipment is required.");
        }

        PickListId = pickListId;
        ShipmentId = shipmentId;
    }
}
