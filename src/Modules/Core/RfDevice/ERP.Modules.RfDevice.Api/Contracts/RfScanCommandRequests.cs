using ERP.Modules.RfDevice.Application.ScanCommands.Commands.SyncScanCommands;
using RfScanSymbology = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanSymbology;

namespace ERP.Modules.RfDevice.Api.Contracts;

public sealed record SubmitScanCommandRequest(
    Guid DeviceId, Guid SessionId, Guid ClientScanId, string RawValue, RfScanSymbology Symbology, string? TargetEntityType,
    Guid? TargetEntityId = null);

public sealed record SyncScanCommandsRequest(Guid DeviceId, Guid SessionId, IReadOnlyCollection<SyncScanCommandItem> Items);
