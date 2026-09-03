using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Inventory.Application.Stock.EventHandlers;
using ERP.Modules.Inventory.Infrastructure.Persistence;
using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using Xunit;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>
/// Verifies the "Inventory Return" step of Sales' Return Request -> Inspection -> Inventory Return ->
/// Credit Note -> Accounting flow: approving a Sales Return increases On-Hand Quantity as a new,
/// distinctly-lotted StockItem, and redelivering the same notification does not double-credit stock
/// (the lot-number idempotency key).
/// </summary>
public class InventoryStockReturnRequestedHandlerTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private readonly InventoryUnitOfWork _unitOfWork;

    public InventoryStockReturnRequestedHandlerTests()
    {
        _unitOfWork = new InventoryUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
    }

    [Fact]
    public async Task Handle_Should_ReceiveReturnedGoods_AsANewDistinctlyLottedStockItem()
    {
        var companyId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var stockItemRepository = new StockItemRepository(_factory.Context);
        var handler = new InventoryStockReturnRequestedHandler(stockItemRepository, _unitOfWork);

        var notification = new InventoryStockReturnRequested(
            tenantId, companyId, "Sales.SalesReturn", Guid.NewGuid().ToString(), warehouseId,
            [new InventoryStockReturnLine(productId, 5m)]);

        await handler.Handle(notification, CancellationToken.None);

        var stockItems = await stockItemRepository.GetAvailableAsync(companyId, productId, warehouseId);
        stockItems.Should().ContainSingle();
        stockItems.Single().OnHandQuantity.Should().Be(5m);
        stockItems.Single().LotNumber.Should().Be($"RETURN-{notification.SourceEntityId}");
    }

    [Fact]
    public async Task Handle_Should_BeIdempotent_When_RedeliveredForTheSameReturn()
    {
        var companyId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var stockItemRepository = new StockItemRepository(_factory.Context);
        var handler = new InventoryStockReturnRequestedHandler(stockItemRepository, _unitOfWork);

        var notification = new InventoryStockReturnRequested(
            tenantId, companyId, "Sales.SalesReturn", Guid.NewGuid().ToString(), warehouseId,
            [new InventoryStockReturnLine(productId, 5m)]);

        await handler.Handle(notification, CancellationToken.None);
        await handler.Handle(notification, CancellationToken.None);

        var stockItems = await stockItemRepository.GetAvailableAsync(companyId, productId, warehouseId);
        stockItems.Should().ContainSingle("redelivering the same return must not double-credit stock");
        stockItems.Single().OnHandQuantity.Should().Be(5m);
    }

    public void Dispose() => _factory.Dispose();
}
