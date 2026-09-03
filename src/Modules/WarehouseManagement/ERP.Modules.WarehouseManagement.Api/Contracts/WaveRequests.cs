using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.Api.Contracts;

public sealed record CreateWaveRequest(Guid WarehouseId, IReadOnlyCollection<Guid> PickListIds, WavePriority Priority, string? Remark);

public sealed record GenerateWaveRequest(Guid WarehouseId, int MaxPickLists, WavePriority Priority, string? Remark);

public sealed record ChangeWavePriorityRequest(WavePriority Priority);
