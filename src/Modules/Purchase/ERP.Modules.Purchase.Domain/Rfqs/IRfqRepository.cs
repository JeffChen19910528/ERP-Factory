using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.Rfqs;

public interface IRfqRepository : IRepository<Rfq, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
