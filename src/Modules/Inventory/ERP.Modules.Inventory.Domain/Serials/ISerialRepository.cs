using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Serials;

public interface ISerialRepository : IRepository<Serial, Guid>
{
    Task<Serial?> GetBySerialNumberAsync(Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default);
}
