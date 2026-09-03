using RfDeviceType = global::ERP.Modules.RfDevice.Domain.Devices.RfDeviceType;

namespace ERP.Modules.RfDevice.Api.Contracts;

public sealed record RegisterDeviceRequest(string DeviceCode, RfDeviceType DeviceType, string? SerialNumber, string? Remark);

public sealed record UpdateDeviceRequest(string? SerialNumber, string? Remark);

public sealed record AssignDeviceRequest(Guid? UserId, Guid? WarehouseId);
