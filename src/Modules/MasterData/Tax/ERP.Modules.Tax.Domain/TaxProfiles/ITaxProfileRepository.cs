using ERP.SharedKernel.Domain;

namespace ERP.Modules.Tax.Domain.TaxProfiles;

public interface ITaxProfileRepository : IRepository<TaxProfile, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
