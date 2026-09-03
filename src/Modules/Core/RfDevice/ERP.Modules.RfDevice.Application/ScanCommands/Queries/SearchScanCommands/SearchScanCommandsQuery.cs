using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
using ERP.Modules.RfDevice.Domain.ScanCommands;
using MediatR;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Queries.SearchScanCommands;

public sealed record SearchScanCommandsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? DeviceId, RfScanCommandStatus? Status)
    : IQuery<PagedResult<RfScanCommandDto>>;

public interface IRfScanCommandSearchReadStore
{
    Task<PagedResult<RfScanCommandDto>> SearchAsync(SearchScanCommandsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchScanCommandsQueryHandler(IRfScanCommandSearchReadStore readStore)
    : IRequestHandler<SearchScanCommandsQuery, PagedResult<RfScanCommandDto>>
{
    public Task<PagedResult<RfScanCommandDto>> Handle(SearchScanCommandsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
