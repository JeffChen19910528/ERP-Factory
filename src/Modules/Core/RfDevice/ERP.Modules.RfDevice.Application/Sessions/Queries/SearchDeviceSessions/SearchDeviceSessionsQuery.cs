using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Sessions.Dtos;
using ERP.Modules.RfDevice.Domain.Sessions;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Sessions.Queries.SearchDeviceSessions;

public sealed record SearchDeviceSessionsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? DeviceId, RfDeviceSessionStatus? Status)
    : IQuery<PagedResult<RfDeviceSessionDto>>;

public interface IRfDeviceSessionSearchReadStore
{
    Task<PagedResult<RfDeviceSessionDto>> SearchAsync(SearchDeviceSessionsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchDeviceSessionsQueryHandler(IRfDeviceSessionSearchReadStore readStore)
    : IRequestHandler<SearchDeviceSessionsQuery, PagedResult<RfDeviceSessionDto>>
{
    public Task<PagedResult<RfDeviceSessionDto>> Handle(SearchDeviceSessionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
