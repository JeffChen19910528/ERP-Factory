using ERP.Modules.Inventory.Domain.Reservations.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Reservations;

/// <summary>
/// Aggregate Root - one reservation request from another module's document (e.g. a Sales Order),
/// tracking what was requested (`RequestLines`), what was actually allocated against real stock
/// (`Allocations`, possibly split across multiple lots/warehouses per line - "Multiple Warehouse
/// Reservation"), and a full audit trail (`History`). This aggregate coordinates but never itself
/// mutates `StockItem` (a separate aggregate, same module) - the Application layer's
/// ReserveInventoryCommandHandler loads/mutates StockItem instances and records the outcome here in
/// one transaction (module-boundary-standard.md's "One Aggregate, One Transaction" applies across
/// module boundaries, not within a single module's own aggregates - same precedent as SalesOrderApproval
/// + SalesOrder in the Sales module).
/// </summary>
public sealed class InventoryReservation : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ReservationRequestLine> _requestLines = [];
    private readonly List<ReservationAllocation> _allocations = [];
    private readonly List<ReservationHistoryEntry> _history = [];

    public string SourceModule { get; private set; } = null!;

    public string SourceEntityId { get; private set; } = null!;

    public Guid WarehouseId { get; private set; }

    public int Priority { get; private set; }

    public DateTimeOffset? ExpiresAt { get; private set; }

    public InventoryReservationStatus Status { get; private set; }

    public IReadOnlyCollection<ReservationRequestLine> RequestLines => _requestLines.AsReadOnly();

    public IReadOnlyCollection<ReservationAllocation> Allocations => _allocations.AsReadOnly();

    public IReadOnlyCollection<ReservationHistoryEntry> History => _history.AsReadOnly();

    private InventoryReservation()
    {
    }

    private InventoryReservation(
        Guid id, Guid tenantId, Guid companyId, string sourceModule, string sourceEntityId, Guid warehouseId,
        int priority, DateTimeOffset? expiresAt, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        SourceModule = sourceModule;
        SourceEntityId = sourceEntityId;
        WarehouseId = warehouseId;
        Priority = priority;
        ExpiresAt = expiresAt;
        Status = InventoryReservationStatus.Requested;
        MarkCreated(createdBy);
    }

    public static InventoryReservation Create(
        Guid tenantId, Guid companyId, string sourceModule, string sourceEntityId, Guid warehouseId, int priority,
        DateTimeOffset? expiresAt, IReadOnlyCollection<(Guid ProductId, decimal Quantity, Guid? WarehouseId)> lines,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(sourceModule) || string.IsNullOrWhiteSpace(sourceEntityId))
        {
            throw new DomainException("RESERVATION_SOURCE_REQUIRED", "SourceModule and SourceEntityId are required.");
        }

        if (lines.Count == 0)
        {
            throw new DomainException("RESERVATION_NO_LINES", "A reservation requires at least one line.");
        }

        var reservation = new InventoryReservation(Guid.NewGuid(), tenantId, companyId, sourceModule, sourceEntityId, warehouseId, priority, expiresAt, createdBy);

        var lineNumber = 1;
        foreach (var line in lines)
        {
            reservation._requestLines.Add(new ReservationRequestLine(reservation.Id, lineNumber, line.ProductId, line.Quantity, line.WarehouseId));
            lineNumber++;
        }

        reservation._history.Add(new ReservationHistoryEntry(reservation.Id, ReservationHistoryAction.Requested, createdBy, warehouseId, null, null, null, "Reservation requested."));
        reservation.RaiseDomainEvent(new InventoryReservationCreated(reservation.Id, tenantId, companyId, sourceModule, sourceEntityId));
        return reservation;
    }

    /// <summary>Records one allocation against a specific StockItem lot - called once per lot the
    /// Application layer's allocation loop draws from. Does not itself recompute the aggregate's
    /// overall Status; call CompleteAllocationPass() once all lines have been processed.</summary>
    public void RecordAllocation(
        int lineNumber, Guid warehouseId, Guid stockItemId, string? lotNumber, string? batchNumber, decimal quantity,
        IEnumerable<string>? serialNumbers, Guid actorId)
    {
        var line = _requestLines.FirstOrDefault(l => l.LineNumber == lineNumber)
            ?? throw new EntityNotFoundException("ReservationRequestLine", lineNumber);

        line.RecordAllocation(quantity);
        _allocations.Add(new ReservationAllocation(Id, lineNumber, line.ProductId, warehouseId, stockItemId, lotNumber, batchNumber, quantity, serialNumbers));
        _history.Add(new ReservationHistoryEntry(Id, ReservationHistoryAction.Allocated, actorId, warehouseId, lotNumber, serialNumbers?.FirstOrDefault(), quantity, "Allocated from stock."));
        MarkUpdated(actorId);
    }

    /// <summary>Recomputes the overall Status after a batch of RecordAllocation calls - Reserved if
    /// every line is fully satisfied, PartiallyReserved if some quantity was allocated but not all
    /// ("Support Partial Reservation"), otherwise stays Requested (nothing could be allocated at all).</summary>
    public void CompleteAllocationPass(Guid actorId)
    {
        if (_requestLines.All(l => l.RemainingQuantity == 0))
        {
            Status = InventoryReservationStatus.Reserved;
            MarkUpdated(actorId);
            RaiseDomainEvent(new InventoryReservationCompleted(Id, SourceModule, SourceEntityId));
            return;
        }

        if (_requestLines.Any(l => l.AllocatedQuantity > 0))
        {
            Status = InventoryReservationStatus.PartiallyReserved;
            MarkUpdated(actorId);
            RaiseDomainEvent(new InventoryReservationPartiallyReserved(Id, SourceModule, SourceEntityId));
        }
    }

    /// <summary>Full, reversible release of every still-active allocation - "Cancelled orders
    /// automatically release reservations". The Application layer must roll back each returned
    /// allocation's quantity on its StockItem itself (this aggregate has no reference to StockItem);
    /// call `Allocations.Where(a => !a.IsReleased)` beforehand to know what needs rolling back.</summary>
    public void Release(Guid actorId, string? reason)
    {
        EnsureActive();
        ReleaseAllActiveAllocations(actorId, reason);
        Status = InventoryReservationStatus.Released;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InventoryReservationReleased(Id, SourceModule, SourceEntityId, reason));
    }

    public void Cancel(Guid actorId, string? reason)
    {
        EnsureActive();
        ReleaseAllActiveAllocations(actorId, reason);
        Status = InventoryReservationStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InventoryReservationCancelled(Id, SourceModule, SourceEntityId, reason));
    }

    public void Expire(Guid actorId)
    {
        EnsureActive();
        ReleaseAllActiveAllocations(actorId, "Reservation expired.");
        Status = InventoryReservationStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InventoryReservationExpired(Id, SourceModule, SourceEntityId));
    }

    /// <summary>Rolls back a single allocation (e.g. correcting a bad lot pick) without releasing the
    /// whole reservation - "Reservation shall support rollback" at the allocation level, distinct from
    /// Release/Cancel/Expire's document-level rollback.</summary>
    public void RollbackAllocation(Guid allocationId, Guid actorId, string reason)
    {
        var allocation = _allocations.FirstOrDefault(a => a.Id == allocationId && !a.IsReleased)
            ?? throw new EntityNotFoundException("ReservationAllocation", allocationId);

        allocation.MarkReleased();
        var line = _requestLines.First(l => l.LineNumber == allocation.LineNumber);
        line.RecordRelease(allocation.Quantity);

        _history.Add(new ReservationHistoryEntry(
            Id, ReservationHistoryAction.RolledBack, actorId, allocation.WarehouseId, allocation.LotNumber,
            allocation.SerialNumbers.FirstOrDefault(), allocation.Quantity, reason));

        Status = _requestLines.Any(l => l.AllocatedQuantity > 0) ? InventoryReservationStatus.PartiallyReserved : InventoryReservationStatus.Requested;
        MarkUpdated(actorId);
    }

    /// <summary>Records that a Shipment has issued (permanently consumed) part or all of one
    /// allocation's quantity - "Shipment shall consume Reserved Quantity". Does not itself touch
    /// StockItem; the caller must have already called StockItem.Issue(quantity, actorId) for the same
    /// amount on the allocation's own StockItem. Unlike RollbackAllocation, a fulfilled quantity is
    /// never restored to the request line's RemainingQuantity - it genuinely left stock.</summary>
    public void FulfillAllocation(Guid allocationId, decimal quantity, Guid actorId)
    {
        var allocation = _allocations.FirstOrDefault(a => a.Id == allocationId && !a.IsReleased)
            ?? throw new EntityNotFoundException("ReservationAllocation", allocationId);

        allocation.RecordFulfillment(quantity);

        _history.Add(new ReservationHistoryEntry(
            Id, ReservationHistoryAction.Fulfilled, actorId, allocation.WarehouseId, allocation.LotNumber,
            allocation.SerialNumbers.FirstOrDefault(), quantity, "Fulfilled by shipment."));

        MarkUpdated(actorId);
    }

    /// <summary>"Shipment shall automatically release remaining reservation when shipment is
    /// completed" - releases every allocation that still has quantity left to fulfill (the caller must
    /// have already rolled those quantities back on their StockItem via ReleaseReservation), and marks
    /// the reservation Fulfilled. Allocations already fully consumed by FulfillAllocation are left
    /// untouched. Safe to call even if every allocation was already fully fulfilled (no-op release,
    /// just the status transition).</summary>
    public void CompleteFulfillment(Guid actorId, string? reason)
    {
        EnsureActive();

        foreach (var allocation in _allocations.Where(a => !a.IsReleased && a.RemainingToFulfill > 0))
        {
            var toRelease = allocation.RemainingToFulfill;
            allocation.MarkReleased();
            var line = _requestLines.First(l => l.LineNumber == allocation.LineNumber);
            line.RecordRelease(toRelease);

            _history.Add(new ReservationHistoryEntry(
                Id, ReservationHistoryAction.Released, actorId, allocation.WarehouseId, allocation.LotNumber,
                allocation.SerialNumbers.FirstOrDefault(), toRelease, reason ?? "Shipment completed - releasing remaining reservation."));
        }

        Status = InventoryReservationStatus.Fulfilled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new InventoryReservationFulfilled(Id, SourceModule, SourceEntityId));
    }

    private void ReleaseAllActiveAllocations(Guid actorId, string? reason)
    {
        foreach (var allocation in _allocations.Where(a => !a.IsReleased))
        {
            allocation.MarkReleased();
            var line = _requestLines.First(l => l.LineNumber == allocation.LineNumber);
            line.RecordRelease(allocation.Quantity);

            _history.Add(new ReservationHistoryEntry(
                Id, ReservationHistoryAction.Released, actorId, allocation.WarehouseId, allocation.LotNumber,
                allocation.SerialNumbers.FirstOrDefault(), allocation.Quantity, reason));
        }
    }

    private void EnsureActive()
    {
        if (Status is InventoryReservationStatus.Released or InventoryReservationStatus.Cancelled or InventoryReservationStatus.Expired)
        {
            throw new BusinessRuleViolationException("RESERVATION_NOT_ACTIVE", $"This reservation is already {Status} and cannot be modified.");
        }
    }
}
