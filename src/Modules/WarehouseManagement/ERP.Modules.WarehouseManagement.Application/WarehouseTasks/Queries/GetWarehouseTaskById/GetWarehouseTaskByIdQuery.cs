using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Mapping;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskById;

public sealed record GetWarehouseTaskByIdQuery(Guid WarehouseTaskId) : IQuery<WarehouseTaskDto>;

public sealed class GetWarehouseTaskByIdQueryHandler(IWarehouseTaskRepository taskRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetWarehouseTaskByIdQuery, WarehouseTaskDto>
{
    public async Task<WarehouseTaskDto> Handle(GetWarehouseTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await taskRepository.GetByIdAsync(request.WarehouseTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("WarehouseTask", request.WarehouseTaskId);

        task.EnsureBelongsToCompany(companyId);

        return task.ToDto();
    }
}
