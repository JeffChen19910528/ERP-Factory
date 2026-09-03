using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.ShipmentRequests;

/// <summary>Child entity - references the originating SalesOrderLine so partial/multiple shipments
/// (sales-domain-knowledge.md's Shipment Strategy: "Allow Partial Shipment, Multiple Shipment") can be
/// tracked back to their source line without Sales owning a running "quantity shipped" counter on
/// SalesOrderLine itself (that ledger belongs to Inventory once it exists).</summary>
public sealed class ShipmentRequestLine : Entity<Guid>
{
    public Guid ShipmentRequestId { get; private set; }

    public Guid SalesOrderLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    private ShipmentRequestLine()
    {
    }

    internal ShipmentRequestLine(Guid shipmentRequestId, Guid salesOrderLineId, Guid productId, decimal quantity)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("SHIPMENT_REQUEST_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        ShipmentRequestId = shipmentRequestId;
        SalesOrderLineId = salesOrderLineId;
        ProductId = productId;
        Quantity = quantity;
    }
}
