using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Sales.Domain.SalesReturns.Events;
using MediatR;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.EventHandlers;

/// <summary>
/// Closes the "Inventory Return" step of "Return Request -> Inspection -> Inventory Return -> Credit
/// Note -> Accounting" (docs/knowledge/sales/sales-domain-knowledge.md's Return Strategy) now that the
/// Inventory module exists. Publishes the shared InventoryStockReturnRequested contract towards
/// Inventory rather than calling it directly, the same "shared contract, no compile-time cross-module
/// Domain reference" pattern as InventoryReservationRequested/InventoryStockIssueRequested. Inspection
/// has no dedicated concept anywhere in this platform (documented as a deliberate simplification, same
/// as the SalesReturn aggregate's own class doc comment); Credit Note/Accounting remain Finance's,
/// which does not exist yet.
/// </summary>
public sealed class SalesReturnApprovedInventoryReturnHandler(
    SalesReturnRepository salesReturnRepository, IPublisher publisher)
    : INotificationHandler<DomainEventNotification<SalesReturnApproved>>
{
    private const string SourceModule = "Sales.SalesReturn";

    public async Task Handle(DomainEventNotification<SalesReturnApproved> notification, CancellationToken cancellationToken)
    {
        var salesReturn = await salesReturnRepository.GetByIdAsync(notification.DomainEvent.SalesReturnId, cancellationToken);
        if (salesReturn is null)
        {
            return;
        }

        var lines = salesReturn.Lines
            .GroupBy(l => l.ProductId)
            .Select(g => new InventoryStockReturnLine(g.Key, g.Sum(l => l.Quantity)))
            .ToArray();

        await publisher.Publish(
            new InventoryStockReturnRequested(
                salesReturn.TenantId, salesReturn.CompanyId, SourceModule, salesReturn.Id.ToString(), salesReturn.WarehouseId, lines),
            cancellationToken);
    }
}
