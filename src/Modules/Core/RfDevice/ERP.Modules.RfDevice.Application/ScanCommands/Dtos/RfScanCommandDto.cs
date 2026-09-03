namespace ERP.Modules.RfDevice.Application.ScanCommands.Dtos;

public sealed record RfScanCommandDto(
    Guid Id,
    Guid DeviceId,
    Guid SessionId,
    Guid ClientScanId,
    string RawValue,
    string Symbology,
    string? TargetEntityType,
    string Status,
    string? FailureReason,
    IReadOnlyDictionary<string, string> ParsedFields);

public sealed record SyncScanResultDto(Guid ClientScanId, Guid? RfScanCommandId, string Status, string? FailureReason);
