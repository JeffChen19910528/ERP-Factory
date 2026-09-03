using ERP.Modules.Identity.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Identity.Infrastructure.Persistence.Repositories;

public sealed class TenantRepository(IdentityDbContext dbContext) : EfRepository<Tenant, Guid>(dbContext), ITenantRepository
{
    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.Tenants.AnyAsync(t => t.Code == code.ToUpper(), cancellationToken);

}
