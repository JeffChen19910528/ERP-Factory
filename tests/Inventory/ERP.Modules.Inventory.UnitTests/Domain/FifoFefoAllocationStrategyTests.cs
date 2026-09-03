using ERP.Modules.Inventory.Domain.Reservations.Services;
using ERP.Modules.Inventory.Domain.Stock;
using FluentAssertions;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class FifoFefoAllocationStrategyTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static StockItem Lot(string lotNumber, DateOnly receivedDate, DateOnly? expirationDate = null) =>
        StockItem.Receive(Guid.NewGuid(), Guid.NewGuid(), ProductId, WarehouseId, lotNumber, null, expirationDate, receivedDate, 10m, ActorId);

    [Fact]
    public void OrderForAllocation_Should_UseFifo_When_NoCandidateHasAnExpirationDate()
    {
        var oldest = Lot("LOT-OLD", new DateOnly(2026, 1, 1));
        var newest = Lot("LOT-NEW", new DateOnly(2026, 6, 1));

        var ordered = new FifoFefoAllocationStrategy().OrderForAllocation([newest, oldest]);

        ordered.Select(s => s.LotNumber).Should().ContainInOrder("LOT-OLD", "LOT-NEW");
    }

    [Fact]
    public void OrderForAllocation_Should_UseFefo_When_AnyCandidateHasAnExpirationDate()
    {
        var receivedFirst_expiresLast = Lot("LOT-A", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));
        var receivedLast_expiresFirst = Lot("LOT-B", new DateOnly(2026, 6, 1), new DateOnly(2026, 3, 1));

        var ordered = new FifoFefoAllocationStrategy().OrderForAllocation([receivedFirst_expiresLast, receivedLast_expiresFirst]);

        ordered.Select(s => s.LotNumber).Should().ContainInOrder("LOT-B", "LOT-A");
    }

    [Fact]
    public void OrderForAllocation_Should_PlaceNonExpiring_Lots_AfterExpiring_Lots_UnderFefo()
    {
        var neverExpires = Lot("LOT-NOEXP", new DateOnly(2026, 1, 1), expirationDate: null);
        var expiresSoon = Lot("LOT-EXP", new DateOnly(2026, 6, 1), new DateOnly(2026, 7, 1));

        var ordered = new FifoFefoAllocationStrategy().OrderForAllocation([neverExpires, expiresSoon]);

        ordered.Select(s => s.LotNumber).Should().ContainInOrder("LOT-EXP", "LOT-NOEXP");
    }
}
