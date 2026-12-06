using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Devices.Dtos;
using ERP.Modules.RfDevice.Application.Devices.Queries.SearchDevices;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.ReadStores;

public sealed class RfDeviceSearchReadStore(RfDeviceDbContext dbContext) : IRfDeviceSearchReadStore
{
    public async Task<PagedResult<RfDeviceDto>> SearchAsync(SearchDevicesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var devices = dbContext.RfDevices.AsNoTracking().Where(d => d.CompanyId == query.CompanyId).AsQueryable();

        if (query.DeviceType.HasValue)
        {
            devices = devices.Where(d => d.DeviceType == query.DeviceType.Value);
        }

        if (query.Status.HasValue)
        {
            devices = devices.Where(d => d.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            devices = devices.Where(d => d.DeviceCode.Contains(keyword));
        }

        devices = parameters.Sort switch
        {
            "deviceCode" => parameters.Descending ? devices.OrderByDescending(d => d.DeviceCode) : devices.OrderBy(d => d.DeviceCode),
            _ => devices.OrderByDescending(d => d.CreatedAt)
        };

        var totalCount = await devices.LongCountAsync(cancellationToken);

        var page = await devices
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = page.Select(d => new RfDeviceDto(
            d.Id, d.DeviceCode, d.DeviceType.ToString(), d.Status.ToString(), d.SerialNumber, d.Remark,
            d.AssignedToUserId, d.AssignedToWarehouseId)).ToList();

        return new PagedResult<RfDeviceDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
