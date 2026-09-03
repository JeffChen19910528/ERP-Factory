using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Tenants;

public interface ITenantRepository : IRepository<Tenant, Guid>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
}
