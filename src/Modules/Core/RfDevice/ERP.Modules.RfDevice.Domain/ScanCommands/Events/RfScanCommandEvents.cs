using ERP.SharedKernel.Domain;

namespace ERP.Modules.RfDevice.Domain.ScanCommands.Events;

public sealed record RfScanCommandReceived(Guid RfScanCommandId, Guid TenantId, Guid CompanyId, Guid DeviceId, Guid SessionId) : DomainEvent;

public sealed record RfScanCommandParsed(Guid RfScanCommandId) : DomainEvent;

public sealed record RfScanCommandFailed(Guid RfScanCommandId, string FailureReason) : DomainEvent;

/// <summary>"RF only dispatches commands" (architecture rule) - this event is the dispatch itself; this
/// sprint has no consumer for it (Business Rule 7, docs/specifications/usecases/core/RfDeviceFoundation.md).</summary>
public sealed record RfScanCommandDispatched(Guid RfScanCommandId, Guid TenantId, Guid CompanyId, string? TargetEntityType) : DomainEvent;
