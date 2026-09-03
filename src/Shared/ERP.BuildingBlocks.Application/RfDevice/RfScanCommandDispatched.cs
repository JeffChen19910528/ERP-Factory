using MediatR;

namespace ERP.BuildingBlocks.Application.RfDevice;

/// <summary>
/// Published by the RF Device module whenever a scanned value has been successfully parsed by Barcode
/// Foundation and reaches Dispatched. Lives here (not in RfDevice's own Domain) so that any business module
/// can react to a scan - "RF only dispatches commands. Business modules consume RF services." (RF Device
/// Foundation's own architecture rule) - without taking a compile-time dependency on
/// ERP.Modules.RfDevice.Domain, mirroring the existing ApprovalOutcomeAnnounced/AuditEntryRequested/
/// NotificationRequested pattern exactly (see ApprovalOutcomeAnnounced's own doc comment).
/// </summary>
public sealed record RfScanCommandDispatched(
    Guid RfScanCommandId,
    Guid TenantId,
    Guid CompanyId,
    Guid DeviceId,
    Guid SessionId,
    string? TargetEntityType,
    Guid? TargetEntityId,
    string RawValue,
    string Symbology,
    IReadOnlyDictionary<string, string> ParsedFields) : INotification;
