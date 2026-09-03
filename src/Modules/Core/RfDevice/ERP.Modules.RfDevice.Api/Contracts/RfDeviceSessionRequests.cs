namespace ERP.Modules.RfDevice.Api.Contracts;

public sealed record LoginDeviceRequest(Guid DeviceId, Guid UserId);
