using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.Modules.Purchase.Domain.PurchaseRequests;
using FluentAssertions;
using PurchaseRequestAggregate = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.UnitTests.Application;

public class RfqLineDerivationTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PurchaseRequestAggregate PurchaseRequestWithLine(Guid productId, decimal quantity, Guid warehouseId, string? description = null)
    {
        var request = PurchaseRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "pr-derive", Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(productId, description, quantity, warehouseId, null, ActorId);
        return request;
    }

    [Fact]
    public void Derive_Should_SumQuantities_ForSameProductAndWarehouse_AcrossMultipleSourceRequests()
    {
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        var lines = PurchaseRequestWithLine(productId, 3m, warehouseId, "from request A").Lines
            .Concat(PurchaseRequestWithLine(productId, 2m, warehouseId, "from request B").Lines);

        var derived = RfqLineDerivation.Derive(lines);

        derived.Should().ContainSingle();
        derived.Single().ProductId.Should().Be(productId);
        derived.Single().WarehouseId.Should().Be(warehouseId);
        derived.Single().Quantity.Should().Be(5m);
    }

    [Fact]
    public void Derive_Should_KeepSeparateLines_ForDifferentWarehouses()
    {
        var productId = Guid.NewGuid();
        var warehouseId1 = Guid.NewGuid();
        var warehouseId2 = Guid.NewGuid();

        var lines = PurchaseRequestWithLine(productId, 3m, warehouseId1).Lines
            .Concat(PurchaseRequestWithLine(productId, 2m, warehouseId2).Lines);

        var derived = RfqLineDerivation.Derive(lines);

        derived.Should().HaveCount(2);
        derived.Should().Contain(l => l.WarehouseId == warehouseId1 && l.Quantity == 3m);
        derived.Should().Contain(l => l.WarehouseId == warehouseId2 && l.Quantity == 2m);
    }
}
