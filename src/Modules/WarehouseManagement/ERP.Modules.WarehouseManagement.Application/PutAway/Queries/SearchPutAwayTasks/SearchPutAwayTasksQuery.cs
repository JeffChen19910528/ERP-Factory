using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;
using MediatR;
using PutAwayTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTaskStatus;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Queries.SearchPutAwayTasks;

public sealed record SearchPutAwayTasksQuery(Guid CompanyId, PagedQueryParameters Parameters, PutAwayTaskStatus? Status)
    : IQuery<PagedResult<PutAwayTaskDto>>;

public interface IPutAwayTaskSearchReadStore
{
    Task<PagedResult<PutAwayTaskDto>> SearchAsync(SearchPutAwayTasksQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchPutAwayTasksQueryHandler(IPutAwayTaskSearchReadStore readStore)
    : IRequestHandler<SearchPutAwayTasksQuery, PagedResult<PutAwayTaskDto>>
{
    public Task<PagedResult<PutAwayTaskDto>> Handle(SearchPutAwayTasksQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
