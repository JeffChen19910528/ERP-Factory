using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Application.Sessions.Queries.SearchDeviceSessions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.ReadStores;

public sealed class RfDeviceSessionSearchReadStore(RfDeviceDbContext dbContext) : IRfDeviceSessionSearchReadStore
{
    public async Task<PagedResult<RfDeviceSessionDto>> SearchAsync(SearchDeviceSessionsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var sessions = dbContext.RfDeviceSessions.AsNoTracking().Where(s => s.CompanyId == query.CompanyId).AsQueryable();

        if (query.DeviceId.HasValue)
        {
            sessions = sessions.Where(s => s.DeviceId == query.DeviceId.Value);
        }

        if (query.Status.HasValue)
        {
            sessions = sessions.Where(s => s.Status == query.Status.Value);
        }

        sessions = sessions.OrderByDescending(s => s.CreatedAt);

        var totalCount = await sessions.LongCountAsync(cancellationToken);

        var page = await sessions
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = page.Select(s => new RfDeviceSessionDto(
            s.Id, s.DeviceId, s.UserId, s.Status.ToString(), s.StartedAt, s.EndedAt, s.LastHeartbeatAt)).ToList();

        return new PagedResult<RfDeviceSessionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
