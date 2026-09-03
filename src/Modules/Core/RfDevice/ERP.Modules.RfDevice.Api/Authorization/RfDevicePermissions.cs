namespace ERP.Modules.RfDevice.Api.Authorization;

/// <summary>
/// Authorization policy codes used by RfDevice Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class RfDevicePermissions
{
    public const string RfDeviceDeviceAssign = "RfDevice.Device.Assign";
    public const string RfDeviceDeviceChangeStatus = "RfDevice.Device.ChangeStatus";
    public const string RfDeviceDeviceRead = "RfDevice.Device.Read";
    public const string RfDeviceDeviceRegister = "RfDevice.Device.Register";
    public const string RfDeviceDeviceUnassign = "RfDevice.Device.Unassign";
    public const string RfDeviceDeviceUpdate = "RfDevice.Device.Update";
    public const string RfDeviceScanRead = "RfDevice.Scan.Read";
    public const string RfDeviceScanSubmit = "RfDevice.Scan.Submit";
    public const string RfDeviceScanSync = "RfDevice.Scan.Sync";
    public const string RfDeviceSessionHeartbeat = "RfDevice.Session.Heartbeat";
    public const string RfDeviceSessionLogin = "RfDevice.Session.Login";
    public const string RfDeviceSessionLogout = "RfDevice.Session.Logout";
    public const string RfDeviceSessionRead = "RfDevice.Session.Read";
}
