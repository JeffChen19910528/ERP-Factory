using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.Shipments;

/// <summary>Child entity - one Product/Quantity being shipped, correlated back to the originating
/// SalesOrderLine so "how much of this order line has shipped so far" can be computed across possibly
/// several Shipments ("Shipment may be partial. Shipment may generate multiple shipments.").</summary>
public sealed class ShipmentLine : Entity<Guid>
{
    public Guid ShipmentId { get; private set; }

    public Guid SalesOrderLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    private ShipmentLine()
    {
    }

    internal ShipmentLine(Guid shipmentId, Guid salesOrderLineId, Guid productId, decimal quantity)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("SHIPMENT_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        ShipmentId = shipmentId;
        SalesOrderLineId = salesOrderLineId;
        ProductId = productId;
        Quantity = quantity;
    }
}
