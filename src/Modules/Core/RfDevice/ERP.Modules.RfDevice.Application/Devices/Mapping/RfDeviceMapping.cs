using ERP.Modules.RfDevice.Application.Devices.Dtos;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.Application.Devices.Mapping;

public static class RfDeviceMapping
{
    public static RfDeviceDto ToDto(this RfDeviceAggregate device) => new(
        device.Id, device.DeviceCode, device.DeviceType.ToString(), device.Status.ToString(), device.SerialNumber,
        device.Remark, device.AssignedToUserId, device.AssignedToWarehouseId);
}
