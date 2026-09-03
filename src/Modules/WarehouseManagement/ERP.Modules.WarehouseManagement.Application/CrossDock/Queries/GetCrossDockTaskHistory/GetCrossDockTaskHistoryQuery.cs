using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;

/// <summary>Cross Dock History - one row per domain event this Task has ever raised (Created/
/// SourceBinConfirmed/ItemConfirmed/DestinationBinConfirmed/ExceptionFlagged/ExceptionResolved/Completed/
/// Cancelled), written eagerly by CrossDockHistoryEventHandler (Infrastructure) as each event is published,
/// ordered by OccurredAt - mirrors GetWaveHistoryQuery exactly (Business Rule 10, docs/specifications/
/// usecases/warehouse/CrossDock.md).</summary>
public sealed record GetCrossDockTaskHistoryQuery(Guid CrossDockTaskId) : IQuery<IReadOnlyCollection<CrossDockHistoryEntryDto>>;

public interface ICrossDockHistoryReadStore
{
    Task<IReadOnlyCollection<CrossDockHistoryEntryDto>> GetHistoryAsync(Guid crossDockTaskId, CancellationToken cancellationToken = default);
}

public sealed class GetCrossDockTaskHistoryQueryHandler(
    ICrossDockTaskRepository crossDockTaskRepository, ICrossDockHistoryReadStore historyReadStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetCrossDockTaskHistoryQuery, IReadOnlyCollection<CrossDockHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<CrossDockHistoryEntryDto>> Handle(GetCrossDockTaskHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        task.EnsureBelongsToCompany(companyId);

        return await historyReadStore.GetHistoryAsync(request.CrossDockTaskId, cancellationToken);
    }
}
