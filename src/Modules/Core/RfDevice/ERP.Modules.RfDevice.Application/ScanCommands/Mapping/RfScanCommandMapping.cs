using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
using ERP.Modules.RfDevice.Domain.ScanCommands;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Mapping;

public static class RfScanCommandMapping
{
    public static RfScanCommandDto ToDto(this RfScanCommand command) => new(
        command.Id, command.DeviceId, command.SessionId, command.ClientScanId, command.RawValue, command.Symbology.ToString(),
        command.TargetEntityType, command.Status.ToString(), command.FailureReason,
        command.ParsedFields.ToDictionary(f => f.Key, f => f.Value));
}
