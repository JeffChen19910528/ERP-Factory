using ERP.SharedKernel.Domain;

namespace ERP.Modules.Inventory.Domain.Lots;

public interface ILotRepository : IRepository<Lot, Guid>
{
    Task<Lot?> GetByLotNumberAsync(Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default);
}
