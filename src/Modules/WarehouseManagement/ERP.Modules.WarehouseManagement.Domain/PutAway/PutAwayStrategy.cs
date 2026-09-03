namespace ERP.Modules.WarehouseManagement.Domain.PutAway;

/// <summary>Immutable after Create - determines the Suggested Bin at Create time (Business Rule 2,
/// docs/specifications/usecases/warehouse/PutAway.md). Directed Put-away = IsDirected true (FixedBin/
/// NearestEmptyBin/ZoneBased); Manual Put-away = IsDirected false (Manual).</summary>
public enum PutAwayStrategy
{
    FixedBin = 0,
    NearestEmptyBin = 1,
    ZoneBased = 2,
    Manual = 3
}
