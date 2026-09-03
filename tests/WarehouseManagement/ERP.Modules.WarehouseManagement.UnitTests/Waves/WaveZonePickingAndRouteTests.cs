using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveRoute;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveZonePickView;
using ERP.SharedKernel.Context;
using FluentAssertions;
using Moq;
using Bin = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;
using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using PickingStrategy = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickingStrategy;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;
using PickListLineInput = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListLineInput;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.UnitTests.Waves;

/// <summary>
/// Zone Picking (GetWaveZonePickViewQuery) and Route Optimization (GetWaveRouteQuery) - Amendment (2026-07-23),
/// Business Rules 13-14, docs/specifications/usecases/warehouse/WavePicking.md. Both queries reuse the same
/// consolidation logic GetWaveConsolidatedLinesQuery already exercises (covered separately in
/// WavePipelineEndToEndTests) - these tests focus on the additional Zone-grouping and Route-ordering behavior
/// layered on top, using mocked repositories for deterministic Bin resolution instead of the real
/// BinSuggestionPolicy.
/// </summary>
public class WaveZonePickingAndRouteTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Bin CreateBin(string code, string zone, string aisle, string rack, string shelf) =>
        Bin.Create(TenantId, CompanyId, WarehouseId, code, zone, aisle, rack, shelf, BinType.Picking, null, null, null, ActorId);

    private static PickListAggregate CreatePickList(Guid shipmentId, Guid productId, decimal quantity, Guid? suggestedBinId)
    {
        var isDirected = suggestedBinId is not null;
        var line = new PickListLineInput(Guid.NewGuid(), productId, quantity, suggestedBinId, isDirected, Guid.NewGuid());
        return PickListAggregate.Create(
            TenantId, CompanyId, shipmentId, WarehouseId, isDirected ? PickingStrategy.Directed : PickingStrategy.Manual, null, [line], ActorId);
    }

    private static (WaveAggregate Wave, Mock<IWaveRepository> WaveRepository, Mock<IPickListRepository> PickListRepository, Mock<IBinRepository> BinRepository)
        BuildContext(IReadOnlyCollection<PickListAggregate> pickLists, IReadOnlyCollection<Bin> bins)
    {
        var members = pickLists.Select(p => new WaveLineInput(p.Id, p.ShipmentId)).ToList();
        var wave = WaveAggregate.Create(TenantId, CompanyId, WarehouseId, WavePriority.Medium, null, members, ActorId);

        var waveRepository = new Mock<IWaveRepository>();
        waveRepository.Setup(r => r.GetByIdAsync(wave.Id, It.IsAny<CancellationToken>())).ReturnsAsync(wave);

        var pickListRepository = new Mock<IPickListRepository>();
        foreach (var pickList in pickLists)
        {
            pickListRepository.Setup(r => r.GetByIdAsync(pickList.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pickList);
        }

        var binRepository = new Mock<IBinRepository>();
        foreach (var bin in bins)
        {
            binRepository.Setup(r => r.GetByIdAsync(bin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(bin);
        }

        return (wave, waveRepository, pickListRepository, binRepository);
    }

    private static ICurrentUserContext CurrentUser()
    {
        var mock = new Mock<ICurrentUserContext>();
        mock.SetupGet(c => c.CompanyId).Returns(CompanyId);
        mock.SetupGet(c => c.TenantId).Returns(TenantId);
        mock.SetupGet(c => c.UserId).Returns(ActorId);
        return mock.Object;
    }

    [Fact]
    public async Task ZonePickView_Should_GroupRowsByResolvedBinZone()
    {
        var binA = CreateBin("A-01-01-01", "A", "01", "01", "01");
        var binB = CreateBin("B-01-01-01", "B", "01", "01", "01");

        var pickListA = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 5m, binA.Id);
        var pickListB = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 7m, binB.Id);

        var (wave, waveRepository, pickListRepository, binRepository) = BuildContext([pickListA, pickListB], [binA, binB]);

        var handler = new GetWaveZonePickViewQueryHandler(waveRepository.Object, pickListRepository.Object, binRepository.Object, CurrentUser());

        var result = await handler.Handle(new GetWaveZonePickViewQuery(wave.Id), CancellationToken.None);

        result.Should().HaveCount(2);
        result.Should().Contain(g => g.Zone == "A" && g.Lines.Count == 1);
        result.Should().Contain(g => g.Zone == "B" && g.Lines.Count == 1);
    }

    [Fact]
    public async Task ZonePickView_Should_GroupManualStrategyRows_Under_UnassignedZone()
    {
        var binA = CreateBin("A-01-01-01", "A", "01", "01", "01");

        var pickListA = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 5m, binA.Id);
        var pickListManual = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 3m, null);

        var (wave, waveRepository, pickListRepository, binRepository) = BuildContext([pickListA, pickListManual], [binA]);

        var handler = new GetWaveZonePickViewQueryHandler(waveRepository.Object, pickListRepository.Object, binRepository.Object, CurrentUser());

        var result = await handler.Handle(new GetWaveZonePickViewQuery(wave.Id), CancellationToken.None);

        result.Should().HaveCount(2);
        var unassigned = result.Single(g => g.Zone == "Unassigned");
        unassigned.Lines.Should().ContainSingle();
        unassigned.Lines.Single().SuggestedBinId.Should().BeNull();
    }

    [Fact]
    public async Task Route_Should_OrderRows_By_ZoneThenAisleThenRackThenShelf()
    {
        var binA0101 = CreateBin("A-01-01-01", "A", "01", "01", "01");
        var binA0201 = CreateBin("A-01-02-01", "A", "02", "01", "01");
        var binB0101 = CreateBin("B-01-01-01", "B", "01", "01", "01");

        // Deliberately created out of expected route order.
        var pickListB = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 1m, binB0101.Id);
        var pickListA2 = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 1m, binA0201.Id);
        var pickListA1 = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 1m, binA0101.Id);

        var (wave, waveRepository, pickListRepository, binRepository) =
            BuildContext([pickListB, pickListA2, pickListA1], [binA0101, binA0201, binB0101]);

        var handler = new GetWaveRouteQueryHandler(waveRepository.Object, pickListRepository.Object, binRepository.Object, CurrentUser());

        var result = (await handler.Handle(new GetWaveRouteQuery(wave.Id), CancellationToken.None)).ToList();

        result.Should().HaveCount(3);
        result.Select(r => r.BinCode).Should().ContainInOrder("A-01-01-01", "A-01-02-01", "B-01-01-01");
    }

    [Fact]
    public async Task Route_Should_SortUnresolvedManualRows_Last()
    {
        var binA = CreateBin("A-01-01-01", "A", "01", "01", "01");

        var pickListManual = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 1m, null);
        var pickListA = CreatePickList(Guid.NewGuid(), Guid.NewGuid(), 1m, binA.Id);

        var (wave, waveRepository, pickListRepository, binRepository) = BuildContext([pickListManual, pickListA], [binA]);

        var handler = new GetWaveRouteQueryHandler(waveRepository.Object, pickListRepository.Object, binRepository.Object, CurrentUser());

        var result = (await handler.Handle(new GetWaveRouteQuery(wave.Id), CancellationToken.None)).ToList();

        result.Should().HaveCount(2);
        result[0].BinCode.Should().Be("A-01-01-01");
        result[1].BinCode.Should().BeNull();
    }
}
