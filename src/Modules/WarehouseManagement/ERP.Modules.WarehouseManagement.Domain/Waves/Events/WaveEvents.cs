using ERP.SharedKernel.Domain;

namespace ERP.Modules.WarehouseManagement.Domain.Waves.Events;

public sealed record WaveCreated(Guid WaveId, Guid TenantId, Guid CompanyId, Guid WarehouseId, int PickListCount) : DomainEvent;

public sealed record WavePriorityChanged(Guid WaveId, WavePriority PreviousPriority, WavePriority NewPriority) : DomainEvent;

public sealed record WaveReleased(Guid WaveId) : DomainEvent;

public sealed record WaveCompleted(Guid WaveId) : DomainEvent;

public sealed record WaveCancelled(Guid WaveId) : DomainEvent;
