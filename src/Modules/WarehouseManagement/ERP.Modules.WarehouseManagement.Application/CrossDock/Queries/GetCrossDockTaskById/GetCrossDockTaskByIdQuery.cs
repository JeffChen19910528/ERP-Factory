using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Mapping;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskById;

public sealed record GetCrossDockTaskByIdQuery(Guid CrossDockTaskId) : IQuery<CrossDockTaskDto>;

public sealed class GetCrossDockTaskByIdQueryHandler(ICrossDockTaskRepository crossDockTaskRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCrossDockTaskByIdQuery, CrossDockTaskDto>
{
    public async Task<CrossDockTaskDto> Handle(GetCrossDockTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await crossDockTaskRepository.GetByIdAsync(request.CrossDockTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("CrossDockTask", request.CrossDockTaskId);

        task.EnsureBelongsToCompany(companyId);

        return task.ToDto();
    }
}
