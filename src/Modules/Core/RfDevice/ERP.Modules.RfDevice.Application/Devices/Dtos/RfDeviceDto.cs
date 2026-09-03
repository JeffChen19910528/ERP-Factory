namespace ERP.Modules.RfDevice.Application.Devices.Dtos;

public sealed record RfDeviceDto(
    Guid Id,
    string DeviceCode,
    string DeviceType,
    string Status,
    string? SerialNumber,
    string? Remark,
    Guid? AssignedToUserId,
    Guid? AssignedToWarehouseId);
