using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;

/// <summary>Task History - one row per domain event this Task has ever raised (Created/Assigned/
/// PriorityChanged/Started/Completed/Cancelled), written eagerly by WarehouseTaskHistoryEventHandler
/// (Infrastructure) as each event is published, ordered by OccurredAt.</summary>
public sealed record GetWarehouseTaskHistoryQuery(Guid WarehouseTaskId) : IQuery<IReadOnlyCollection<WarehouseTaskHistoryEntryDto>>;

public interface IWarehouseTaskHistoryReadStore
{
    Task<IReadOnlyCollection<WarehouseTaskHistoryEntryDto>> GetHistoryAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default);
}

public sealed class GetWarehouseTaskHistoryQueryHandler(
    IWarehouseTaskRepository taskRepository, IWarehouseTaskHistoryReadStore historyReadStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetWarehouseTaskHistoryQuery, IReadOnlyCollection<WarehouseTaskHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<WarehouseTaskHistoryEntryDto>> Handle(GetWarehouseTaskHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);

        return await historyReadStore.GetHistoryAsync(request.WarehouseTaskId, cancellationToken);
    }
}
