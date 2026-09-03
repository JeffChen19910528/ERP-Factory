using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.PutAway.Dtos;
using ERP.Modules.WarehouseManagement.Application.PutAway.Mapping;
using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Queries.GetPutAwayTaskById;

public sealed record GetPutAwayTaskByIdQuery(Guid PutAwayTaskId) : IQuery<PutAwayTaskDto>;

public sealed class GetPutAwayTaskByIdQueryHandler(IPutAwayTaskRepository putAwayTaskRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPutAwayTaskByIdQuery, PutAwayTaskDto>
{
    public async Task<PutAwayTaskDto> Handle(GetPutAwayTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var task = await putAwayTaskRepository.GetByIdAsync(request.PutAwayTaskId, cancellationToken)
            ?? throw new EntityNotFoundException("PutAwayTask", request.PutAwayTaskId);

        task.EnsureBelongsToCompany(companyId);

        return task.ToDto();
    }
}
