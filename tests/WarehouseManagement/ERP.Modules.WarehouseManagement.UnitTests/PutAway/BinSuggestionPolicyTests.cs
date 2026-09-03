using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.UnitTests.PutAway;

public class BinSuggestionPolicyTests
{
    [Fact]
    public void FixedBin_Should_ReturnExplicitBinId()
    {
        var explicitBinId = Guid.NewGuid();

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.FixedBin, [], null, explicitBinId);

        result.Should().Be(explicitBinId);
    }

    [Fact]
    public void Manual_Should_ReturnExplicitBinId()
    {
        var explicitBinId = Guid.NewGuid();

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.Manual, [], null, explicitBinId);

        result.Should().Be(explicitBinId);
    }

    [Fact]
    public void NearestEmptyBin_Should_PickFirstActiveStorageOrPickingBin_ByCodeOrder()
    {
        var candidates = new[]
        {
            new BinCandidate(Guid.NewGuid(), "B-02", "A", BinStatus.Active, BinType.Storage),
            new BinCandidate(Guid.NewGuid(), "A-01", "A", BinStatus.Active, BinType.Picking),
            new BinCandidate(Guid.NewGuid(), "A-00", "A", BinStatus.Blocked, BinType.Storage),
            new BinCandidate(Guid.NewGuid(), "A-00-B", "A", BinStatus.Active, BinType.Quarantine)
        };

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.NearestEmptyBin, candidates, null, null);

        result.Should().Be(candidates[1].Id);
    }

    [Fact]
    public void NearestEmptyBin_Should_ReturnNull_WhenNoneAvailable()
    {
        var candidates = new[] { new BinCandidate(Guid.NewGuid(), "A-00", "A", BinStatus.Inactive, BinType.Storage) };

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.NearestEmptyBin, candidates, null, null);

        result.Should().BeNull();
    }

    [Fact]
    public void ZoneBased_Should_PickFirstActiveBin_InMatchingZone()
    {
        var candidates = new[]
        {
            new BinCandidate(Guid.NewGuid(), "A-01", "ZONE-A", BinStatus.Active, BinType.Storage),
            new BinCandidate(Guid.NewGuid(), "B-01", "ZONE-B", BinStatus.Active, BinType.Storage)
        };

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.ZoneBased, candidates, "ZONE-B", null);

        result.Should().Be(candidates[1].Id);
    }

    [Fact]
    public void ZoneBased_Should_ReturnNull_WhenZoneCodeMissing()
    {
        var candidates = new[] { new BinCandidate(Guid.NewGuid(), "A-01", "ZONE-A", BinStatus.Active, BinType.Storage) };

        var result = BinSuggestionPolicy.Suggest(PutAwayStrategy.ZoneBased, candidates, null, null);

        result.Should().BeNull();
    }
}
