using ERP.Modules.WarehouseManagement.Domain.Bins;

namespace ERP.Modules.WarehouseManagement.Domain.PutAway;

/// <summary>Pure, I/O-free Bin suggestion logic (Business Rule 2, docs/specifications/usecases/warehouse/
/// PutAway.md). The Application layer loads candidate Bins (via the existing IBinSearchReadStore, same
/// module) before calling this.</summary>
public static class BinSuggestionPolicy
{
    public static Guid? Suggest(PutAwayStrategy strategy, IReadOnlyCollection<BinCandidate> candidates, string? zoneCode, Guid? explicitBinId) =>
        strategy switch
        {
            PutAwayStrategy.FixedBin => explicitBinId,
            PutAwayStrategy.Manual => explicitBinId,
            PutAwayStrategy.NearestEmptyBin => candidates
                .Where(b => b.Status == BinStatus.Active && (b.BinType == BinType.Storage || b.BinType == BinType.Picking))
                .OrderBy(b => b.Code, StringComparer.Ordinal)
                .Select(b => (Guid?)b.Id)
                .FirstOrDefault(),
            PutAwayStrategy.ZoneBased => string.IsNullOrWhiteSpace(zoneCode)
                ? null
                : candidates
                    .Where(b => b.Status == BinStatus.Active && string.Equals(b.ZoneCode, zoneCode, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(b => b.Code, StringComparer.Ordinal)
                    .Select(b => (Guid?)b.Id)
                    .FirstOrDefault(),
            _ => null
        };
}
