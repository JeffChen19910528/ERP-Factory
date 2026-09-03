using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Dashboard.Infrastructure.Persistence.Repositories;

public sealed class DashboardDefinitionRepository(DashboardDbContext dbContext) : EfRepository<DashboardDefinition, Guid>(dbContext), IDashboardDefinitionRepository
{
    public async override Task<DashboardDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.DashboardDefinitions
            .Include(d => d.Widgets)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.DashboardDefinitions.AnyAsync(d => d.TenantId == tenantId && d.Code == code, cancellationToken);

}
