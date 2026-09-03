namespace ERP.Modules.RfDevice.Domain.Devices;

public interface IRfDeviceRepository
{
    Task<RfDevice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeAsync(Guid companyId, string deviceCode, CancellationToken cancellationToken = default);

    void Add(RfDevice device);

    void Update(RfDevice device);
}
