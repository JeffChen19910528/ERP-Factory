using ERP.SharedKernel.Domain;

namespace ERP.Modules.PriceList.Domain.PriceLists;

public interface IPriceListRepository : IRepository<PriceList, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
