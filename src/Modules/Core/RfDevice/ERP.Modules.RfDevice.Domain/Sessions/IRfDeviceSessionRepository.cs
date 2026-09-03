namespace ERP.Modules.RfDevice.Domain.Sessions;

public interface IRfDeviceSessionRepository
{
    Task<RfDeviceSession?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RfDeviceSession?> GetActiveByDeviceIdAsync(Guid deviceId, CancellationToken cancellationToken = default);

    void Add(RfDeviceSession session);

    void Update(RfDeviceSession session);
}
