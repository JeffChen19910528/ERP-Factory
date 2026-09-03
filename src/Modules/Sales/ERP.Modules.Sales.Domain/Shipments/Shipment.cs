using ERP.Modules.Sales.Domain.Shipments.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.Shipments;

/// <summary>
/// Aggregate Root - the physical fulfilment of an Approved and Reserved Sales Order ("Shipment
/// represents physical movement" per docs/knowledge/sales/sales-domain-knowledge.md). Distinct from
/// the existing `ShipmentRequest` aggregate (which only records that a shipment was *asked for*, and
/// stops at Confirmed): `Shipment` is the execution itself - Picking, Packing, carrier/tracking
/// assignment, and Delivery Confirmation - created directly against a Sales Order rather than
/// requiring a ShipmentRequest first, since this feature's own requirements name the Sales Order as
/// the sole precondition ("Only approved and reserved Sales Orders may create Shipment").
/// Multiple Shipments may exist per Sales Order (Partial/Multiple Shipment support) - this aggregate
/// does not decide "am I the last shipment for this order"; the Application layer computes that by
/// comparing shipped quantities across every Shipment for the same SalesOrderId.
/// </summary>
public sealed class Shipment : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ShipmentLine> _lines = [];
    private readonly List<ShipmentHistoryEntry> _history = [];

    public string Code { get; private set; } = null!;

    public Guid SalesOrderId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public ShipmentStatus Status { get; private set; }

    public string? CarrierName { get; private set; }

    public string? CarrierService { get; private set; }

    public string? TrackingNumber { get; private set; }

    public decimal? ShippingCost { get; private set; }

    public DateOnly? ShipDate { get; private set; }

    public DateOnly? EstimatedDeliveryDate { get; private set; }

    public DateOnly? ActualDeliveryDate { get; private set; }

    public string? DeliveryNote { get; private set; }

    public string? Remark { get; private set; }

    public IReadOnlyCollection<ShipmentLine> Lines => _lines.AsReadOnly();

    public IReadOnlyCollection<ShipmentHistoryEntry> History => _history.AsReadOnly();

    private Shipment()
    {
    }

    private Shipment(Guid id, Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid warehouseId, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SalesOrderId = salesOrderId;
        WarehouseId = warehouseId;
        Remark = remark;
        Status = ShipmentStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Shipment Create(Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid warehouseId, string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SHIPMENT_CODE_REQUIRED", "Shipment code is required.");
        }

        var shipment = new Shipment(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), salesOrderId, warehouseId, remark?.Trim(), createdBy);

        shipment._history.Add(new ShipmentHistoryEntry(shipment.Id, ShipmentHistoryAction.Created, createdBy, warehouseId, null, null, ShipmentStatus.Draft, "Shipment created."));
        shipment.RaiseDomainEvent(new ShipmentCreated(shipment.Id, tenantId, companyId, shipment.Code, salesOrderId));
        return shipment;
    }

    public void AddLine(Guid salesOrderLineId, Guid productId, decimal quantity, Guid actorId)
    {
        EnsureEditable();
        _lines.Add(new ShipmentLine(Id, salesOrderLineId, productId, quantity));
        MarkUpdated(actorId);
    }

    /// <summary>"Generate Pick List" - starts warehouse execution; the pick list itself is just this
    /// Shipment's own lines (Product/Quantity/Warehouse), so no separate PickList entity exists.</summary>
    public void GeneratePickList(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SHIPMENT_NO_LINES", "A Shipment requires at least one line before a pick list can be generated.");
        }

        Status = ShipmentStatus.Picking;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.PickListGenerated, actorId, WarehouseId, CarrierName, TrackingNumber, Status, "Pick list generated."));
        RaiseDomainEvent(new ShipmentPickListGenerated(Id));
    }

    public void ConfirmPicking(Guid actorId)
    {
        EnsureStatus(ShipmentStatus.Picking, "Only a shipment currently Picking can have picking confirmed.");

        Status = ShipmentStatus.Packing;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.PickingConfirmed, actorId, WarehouseId, CarrierName, TrackingNumber, Status, "Picking confirmed."));
        RaiseDomainEvent(new ShipmentPickingConfirmed(Id));
    }

    public void ConfirmPacking(Guid actorId)
    {
        EnsureStatus(ShipmentStatus.Packing, "Only a shipment currently Packing can have packing confirmed.");

        Status = ShipmentStatus.ReadyToShip;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.PackingConfirmed, actorId, WarehouseId, CarrierName, TrackingNumber, Status, "Packing confirmed."));
        RaiseDomainEvent(new ShipmentPackingConfirmed(Id));
    }

    /// <summary>"Ship Order" - assigns Carrier Information/Tracking Information/Shipping Cost and
    /// transitions to Shipped. This is the single point at which the Application layer must trigger
    /// Inventory's stock issuance ("Shipment shall decrease On-Hand Quantity. Shipment shall consume
    /// Reserved Quantity.") - nothing before this point has touched real stock, so Cancel is purely
    /// local at every earlier status.</summary>
    public void Ship(string carrierName, string? carrierService, string trackingNumber, decimal? shippingCost, DateOnly shipDate, DateOnly? estimatedDeliveryDate, Guid actorId)
    {
        EnsureStatus(ShipmentStatus.ReadyToShip, "Only a shipment that is Ready To Ship can be shipped.");

        if (string.IsNullOrWhiteSpace(carrierName))
        {
            throw new DomainException("SHIPMENT_CARRIER_REQUIRED", "Carrier name is required to ship an order.");
        }

        if (string.IsNullOrWhiteSpace(trackingNumber))
        {
            throw new DomainException("SHIPMENT_TRACKING_NUMBER_REQUIRED", "A tracking number is required to ship an order.");
        }

        CarrierName = carrierName.Trim();
        CarrierService = carrierService?.Trim();
        TrackingNumber = trackingNumber.Trim();
        ShippingCost = shippingCost;
        ShipDate = shipDate;
        EstimatedDeliveryDate = estimatedDeliveryDate;
        Status = ShipmentStatus.Shipped;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.Shipped, actorId, WarehouseId, CarrierName, TrackingNumber, Status, "Order shipped."));
        RaiseDomainEvent(new ShipmentShipped(Id, SalesOrderId, TrackingNumber));
    }

    public void ConfirmDelivery(DateOnly actualDeliveryDate, string? deliveryNote, Guid actorId)
    {
        EnsureStatus(ShipmentStatus.Shipped, "Only a Shipped order can have delivery confirmed.");

        ActualDeliveryDate = actualDeliveryDate;
        DeliveryNote = deliveryNote?.Trim();
        Status = ShipmentStatus.Delivered;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.DeliveryConfirmed, actorId, WarehouseId, CarrierName, TrackingNumber, Status, deliveryNote));
        RaiseDomainEvent(new ShipmentDeliveryConfirmed(Id));
    }

    /// <summary>"Draft Can Cancel... Shipped Cannot Cancel" - allowed from every status before Shipped,
    /// since no stock has been issued yet at any of those earlier statuses.</summary>
    public void Cancel(string? reason, Guid actorId)
    {
        if (Status is ShipmentStatus.Shipped or ShipmentStatus.Delivered or ShipmentStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("SHIPMENT_INVALID_TRANSITION", $"A {Status} shipment cannot be cancelled.");
        }

        Status = ShipmentStatus.Cancelled;
        MarkUpdated(actorId);
        _history.Add(new ShipmentHistoryEntry(Id, ShipmentHistoryAction.Cancelled, actorId, WarehouseId, CarrierName, TrackingNumber, Status, reason));
        RaiseDomainEvent(new ShipmentCancelled(Id, reason));
    }

    private void EnsureStatus(ShipmentStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new BusinessRuleViolationException("SHIPMENT_INVALID_TRANSITION", message);
        }
    }

    private void EnsureEditable()
    {
        if (Status != ShipmentStatus.Draft)
        {
            throw new BusinessRuleViolationException("SHIPMENT_NOT_EDITABLE", "Only a Draft shipment can be edited.");
        }
    }
}
