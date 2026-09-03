using ERP.Modules.WarehouseManagement.Domain.Bins;

namespace ERP.Modules.WarehouseManagement.Domain.PutAway;

/// <summary>A small projection of Bin, loaded by the Application layer (via the existing
/// IBinSearchReadStore) before calling the pure BinSuggestionPolicy - no I/O inside the policy itself.</summary>
public sealed record BinCandidate(Guid Id, string Code, string ZoneCode, BinStatus Status, BinType BinType);
