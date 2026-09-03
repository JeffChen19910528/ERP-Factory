using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using MediatR;
using CrossDockTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTaskStatus;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.SearchCrossDockTasks;

public sealed record SearchCrossDockTasksQuery(Guid CompanyId, PagedQueryParameters Parameters, CrossDockTaskStatus? Status)
    : IQuery<PagedResult<CrossDockTaskDto>>;

public interface ICrossDockTaskSearchReadStore
{
    Task<PagedResult<CrossDockTaskDto>> SearchAsync(SearchCrossDockTasksQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchCrossDockTasksQueryHandler(ICrossDockTaskSearchReadStore readStore)
    : IRequestHandler<SearchCrossDockTasksQuery, PagedResult<CrossDockTaskDto>>
{
    public Task<PagedResult<CrossDockTaskDto>> Handle(SearchCrossDockTasksQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
