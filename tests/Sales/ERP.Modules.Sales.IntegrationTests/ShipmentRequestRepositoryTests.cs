using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using ShipmentRequestAggregate = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;

namespace ERP.Modules.Sales.IntegrationTests;

public class ShipmentRequestRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new ShipmentRequestRepository(_factory.Context);
        var salesOrderLineId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var shipmentRequest = ShipmentRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "shp-1", Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 5), null, ActorId);
        shipmentRequest.AddLine(salesOrderLineId, productId, 10m, ActorId);
        shipmentRequest.Request(ActorId);

        repository.Add(shipmentRequest);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(shipmentRequest.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SHP-1");
        reloaded.Lines.Should().ContainSingle(l => l.ProductId == productId && l.Quantity == 10m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new ShipmentRequestRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var shipmentRequest = ShipmentRequestAggregate.Create(
            Guid.NewGuid(), companyId1, "shp-1", Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 5), null, ActorId);
        repository.Add(shipmentRequest);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "SHP-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "SHP-1")).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
