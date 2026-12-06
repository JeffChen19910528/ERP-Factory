using ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Permission.Infrastructure.Persistence.ReadStores;

public sealed class PermissionCatalogReadStore(PermissionDbContext dbContext) : IPermissionCatalogReadStore
{
    public async Task<IReadOnlyCollection<PermissionDefinitionDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.PermissionDefinitions.AsNoTracking()
            .OrderBy(p => p.Module).ThenBy(p => p.Resource).ThenBy(p => p.Action)
            .Select(p => new PermissionDefinitionDto(p.Id, p.Code, p.Module, p.Resource, p.Action, p.Description, p.Status.ToString()))
            .ToListAsync(cancellationToken);
}
