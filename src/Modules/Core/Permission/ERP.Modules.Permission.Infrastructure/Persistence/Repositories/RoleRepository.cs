using ERP.Modules.Permission.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Permission.Infrastructure.Persistence.Repositories;

public sealed class RoleRepository(PermissionDbContext dbContext) : EfRepository<Role, Guid>(dbContext), IRoleRepository
{
    public Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(r => r.TenantId == tenantId && r.Code == code, cancellationToken);

    public async Task<IReadOnlyCollection<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        await dbContext.Roles.Where(r => ids.Contains(r.Id)).ToListAsync(cancellationToken);

}
