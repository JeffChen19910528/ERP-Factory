using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Audit.Infrastructure.Persistence.ReadStores;

public sealed class AuditLogSearchReadStore(AuditDbContext dbContext) : IAuditLogSearchReadStore
{
    public async Task<PagedResult<AuditLogDto>> SearchAsync(
        Guid tenantId,
        string? moduleName,
        string? entityName,
        string? entityId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AuditLogs.AsNoTracking().Where(a => a.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(moduleName))
        {
            query = query.Where(a => a.ModuleName == moduleName);
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(a => a.EntityName == entityName);
        }

        if (!string.IsNullOrWhiteSpace(entityId))
        {
            query = query.Where(a => a.EntityId == entityId);
        }

        query = query.OrderByDescending(a => a.OccurredAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var logs = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = logs.Select(a => new AuditLogDto(
            a.Id, a.CompanyId, a.ActorId, a.ActorName, a.ModuleName, a.EntityName, a.EntityId, a.Action, a.OccurredAt)).ToList();

        return new PagedResult<AuditLogDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
