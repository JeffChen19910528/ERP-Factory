using MediatR;

namespace ERP.BuildingBlocks.Application.Inventory;

/// <summary>
/// Published by any business module (starting with Sales) once a document is ready to reserve stock -
/// "Sales requests reservation. Inventory decides. Inventory publishes result." (docs/knowledge/sales/
/// sales-domain-knowledge.md's Inventory Strategy). Lives here (not in the Inventory module's own
/// Domain) so a requesting module never takes a compile-time dependency on Inventory.Domain - the same
/// pattern as ApprovalOutcomeAnnounced for Workflow. `SourceModule`/`SourceEntityId` correlate the
/// resulting InventoryReservation back to whichever document asked for it (e.g. "Sales.SalesOrder" /
/// the SalesOrder's id), mirroring the Workflow module's own TargetModule/TargetEntityId convention.
/// </summary>
public sealed record InventoryReservationRequested(
    Guid TenantId,
    Guid CompanyId,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    int Priority,
    DateTimeOffset? ExpiresAt,
    IReadOnlyCollection<InventoryReservationLineRequested> Lines) : INotification;

public sealed record InventoryReservationLineRequested(Guid ProductId, decimal Quantity, Guid? WarehouseId);

/// <summary>Published to release/cancel a previously requested reservation - e.g. when the requesting
/// Sales Order is cancelled ("Cancelled orders automatically release reservations").</summary>
public sealed record InventoryReservationReleaseRequested(string SourceModule, string SourceEntityId, string Reason) : INotification;

/// <summary>
/// Published when a requesting module's document physically ships/issues stock against a previously
/// requested reservation - e.g. Sales' Shipment feature ("Shipment shall decrease On-Hand Quantity.
/// Shipment shall consume Reserved Quantity."). Lives here for the same reason
/// InventoryReservationRequested does: the publishing module never takes a compile-time dependency on
/// Inventory.Domain. `ReleaseRemainingReservation` lets the publisher say "this was the last shipment
/// for this reservation" ("Shipment shall automatically release remaining reservation when shipment is
/// completed") without Inventory needing to know anything about the requester's own completeness rules.
/// </summary>
public sealed record InventoryStockIssueRequested(
    string SourceModule,
    string SourceEntityId,
    IReadOnlyCollection<InventoryStockIssueLine> Lines,
    bool ReleaseRemainingReservation) : INotification;

public sealed record InventoryStockIssueLine(Guid ProductId, decimal Quantity);

/// <summary>
/// Published when a requesting module's document has an Approved return of previously shipped goods -
/// e.g. Sales' Sales Return feature ("Return generates Return Request -> Inspection -> Inventory
/// Return -> Credit Note -> Accounting"; this covers the "Inventory Return" step only - Inspection has
/// no dedicated concept anywhere in this platform, and Credit Note/Accounting remain Finance's, which
/// does not exist yet). Lives here for the same reason InventoryReservationRequested does. Unlike
/// InventoryStockIssueRequested, this does not correlate back to any existing InventoryReservation -
/// returned goods increase On-Hand Quantity as new stock, they do not restore a prior reservation.
/// </summary>
public sealed record InventoryStockReturnRequested(
    Guid TenantId,
    Guid CompanyId,
    string SourceModule,
    string SourceEntityId,
    Guid WarehouseId,
    IReadOnlyCollection<InventoryStockReturnLine> Lines) : INotification;

public sealed record InventoryStockReturnLine(Guid ProductId, decimal Quantity);
