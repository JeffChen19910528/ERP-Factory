using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using MediatR;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskStatus = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskStatus;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.SearchWarehouseTasks;

public sealed record SearchWarehouseTasksQuery(
    Guid CompanyId,
    PagedQueryParameters Parameters,
    Guid? WarehouseId,
    Guid? ProductId,
    WarehouseTaskType? TaskType,
    WarehouseTaskStatus? Status,
    WarehouseTaskPriority? Priority,
    Guid? AssignedToUserId) : IQuery<PagedResult<WarehouseTaskDto>>;

public interface IWarehouseTaskSearchReadStore
{
    Task<PagedResult<WarehouseTaskDto>> SearchAsync(SearchWarehouseTasksQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchWarehouseTasksQueryHandler(IWarehouseTaskSearchReadStore readStore)
    : IRequestHandler<SearchWarehouseTasksQuery, PagedResult<WarehouseTaskDto>>
{
    public Task<PagedResult<WarehouseTaskDto>> Handle(SearchWarehouseTasksQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
