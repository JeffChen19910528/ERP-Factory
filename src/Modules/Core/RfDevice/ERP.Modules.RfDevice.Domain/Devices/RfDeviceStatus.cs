namespace ERP.Modules.RfDevice.Domain.Devices;

/// <summary>No Delete - Retired is a terminal Status, mirroring Warehouse Task's own "no Delete when not
/// requested" decision (Business Rule 1, docs/specifications/usecases/core/RfDeviceFoundation.md).</summary>
public enum RfDeviceStatus
{
    Registered = 0,
    Active = 1,
    Inactive = 2,
    Retired = 3
}
