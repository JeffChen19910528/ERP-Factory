using ERP.Modules.Permission.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Permission.Infrastructure.Persistence.Repositories;

public sealed class PermissionDefinitionRepository(PermissionDbContext dbContext) : EfRepository<PermissionDefinition, Guid>(dbContext), IPermissionDefinitionRepository
{
    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.PermissionDefinitions.AnyAsync(p => p.Code == code, cancellationToken);

}
