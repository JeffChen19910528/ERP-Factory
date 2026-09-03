using ERP.Modules.Sales.Domain.ShipmentRequests.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.ShipmentRequests;

/// <summary>
/// Aggregate Root. "Shipment represents physical movement... may be partial... may generate multiple
/// shipments" (docs/knowledge/sales/sales-domain-knowledge.md). Sales only records the *request* for
/// a shipment against an Approved SalesOrder; it never reduces inventory itself
/// (module-boundary-standard.md: "Sales Never Updates ... Inventory").
/// </summary>
public sealed class ShipmentRequest : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ShipmentRequestLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid SalesOrderId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public DateOnly RequestedShipDate { get; private set; }

    public string? Remark { get; private set; }

    public ShipmentRequestStatus Status { get; private set; }

    public IReadOnlyCollection<ShipmentRequestLine> Lines => _lines.AsReadOnly();

    private ShipmentRequest()
    {
    }

    private ShipmentRequest(
        Guid id, Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid warehouseId,
        DateOnly requestedShipDate, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SalesOrderId = salesOrderId;
        WarehouseId = warehouseId;
        RequestedShipDate = requestedShipDate;
        Remark = remark;
        Status = ShipmentRequestStatus.Draft;
        MarkCreated(createdBy);
    }

    public static ShipmentRequest Create(
        Guid tenantId, Guid companyId, string code, Guid salesOrderId, Guid warehouseId, DateOnly requestedShipDate,
        string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SHIPMENT_REQUEST_CODE_REQUIRED", "Shipment Request code is required.");
        }

        return new ShipmentRequest(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), salesOrderId, warehouseId,
            requestedShipDate, remark?.Trim(), createdBy);
    }

    public void AddLine(Guid salesOrderLineId, Guid productId, decimal quantity, Guid actorId)
    {
        EnsureEditable();
        _lines.Add(new ShipmentRequestLine(Id, salesOrderLineId, productId, quantity));
        MarkUpdated(actorId);
    }

    public void Request(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SHIPMENT_REQUEST_NO_LINES", "A Shipment Request requires at least one line.");
        }

        Status = ShipmentRequestStatus.Requested;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ShipmentRequested(Id, TenantId, CompanyId, Code, SalesOrderId));
    }

    /// <summary>Confirmed represents Sales' own acknowledgement that the request was handed off;
    /// it is not "shipped" - actual fulfilment status belongs to Inventory once that module exists.</summary>
    public void Confirm(Guid actorId)
    {
        if (Status != ShipmentRequestStatus.Requested)
        {
            throw new BusinessRuleViolationException("SHIPMENT_REQUEST_INVALID_TRANSITION", "Only a Requested shipment request can be confirmed.");
        }

        Status = ShipmentRequestStatus.Confirmed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ShipmentRequestConfirmed(Id));
    }

    public void Cancel(Guid actorId)
    {
        if (Status == ShipmentRequestStatus.Confirmed)
        {
            throw new BusinessRuleViolationException("SHIPMENT_REQUEST_INVALID_TRANSITION", "A Confirmed shipment request cannot be cancelled.");
        }

        if (Status == ShipmentRequestStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("SHIPMENT_REQUEST_INVALID_TRANSITION", "Already cancelled.");
        }

        Status = ShipmentRequestStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ShipmentRequestCancelled(Id));
    }

    private void EnsureEditable()
    {
        if (Status != ShipmentRequestStatus.Draft)
        {
            throw new BusinessRuleViolationException("SHIPMENT_REQUEST_NOT_EDITABLE", "Only a Draft shipment request can be edited.");
        }
    }
}
