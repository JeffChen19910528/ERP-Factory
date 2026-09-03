namespace ERP.Modules.RfDevice.Domain.ScanCommands;

public interface IRfScanCommandRepository
{
    Task<RfScanCommand?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RfScanCommand?> GetByClientScanIdAsync(Guid deviceId, Guid clientScanId, CancellationToken cancellationToken = default);

    void Add(RfScanCommand command);

    void Update(RfScanCommand command);
}
