using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Devices.Dtos;
using ERP.Modules.RfDevice.Domain.Devices;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Queries.SearchDevices;

public sealed record SearchDevicesQuery(Guid CompanyId, PagedQueryParameters Parameters, RfDeviceType? DeviceType, RfDeviceStatus? Status)
    : IQuery<PagedResult<RfDeviceDto>>;

public interface IRfDeviceSearchReadStore
{
    Task<PagedResult<RfDeviceDto>> SearchAsync(SearchDevicesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchDevicesQueryHandler(IRfDeviceSearchReadStore readStore) : IRequestHandler<SearchDevicesQuery, PagedResult<RfDeviceDto>>
{
    public Task<PagedResult<RfDeviceDto>> Handle(SearchDevicesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
