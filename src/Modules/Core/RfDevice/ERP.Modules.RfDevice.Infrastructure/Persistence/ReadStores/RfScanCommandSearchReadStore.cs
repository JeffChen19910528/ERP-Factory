using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
using ERP.Modules.RfDevice.Application.ScanCommands.Queries.SearchScanCommands;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.ReadStores;

public sealed class RfScanCommandSearchReadStore(RfDeviceDbContext dbContext) : IRfScanCommandSearchReadStore
{
    public async Task<PagedResult<RfScanCommandDto>> SearchAsync(SearchScanCommandsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var commands = dbContext.RfScanCommands.AsNoTracking().Include(c => c.ParsedFields).Where(c => c.CompanyId == query.CompanyId).AsQueryable();

        if (query.DeviceId.HasValue)
        {
            commands = commands.Where(c => c.DeviceId == query.DeviceId.Value);
        }

        if (query.Status.HasValue)
        {
            commands = commands.Where(c => c.Status == query.Status.Value);
        }

        commands = commands.OrderByDescending(c => c.CreatedAt);

        var totalCount = await commands.LongCountAsync(cancellationToken);

        var page = await commands
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = page.Select(c => new RfScanCommandDto(
            c.Id, c.DeviceId, c.SessionId, c.ClientScanId, c.RawValue, c.Symbology.ToString(), c.TargetEntityType,
            c.Status.ToString(), c.FailureReason, c.ParsedFields.ToDictionary(f => f.Key, f => f.Value))).ToList();

        return new PagedResult<RfScanCommandDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
