using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Picking.Dtos;
using ERP.Modules.WarehouseManagement.Application.Picking.Mapping;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Queries.GetPickListById;

public sealed record GetPickListByIdQuery(Guid PickListId) : IQuery<PickListDto>;

public sealed class GetPickListByIdQueryHandler(IPickListRepository pickListRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPickListByIdQuery, PickListDto>
{
    public async Task<PickListDto> Handle(GetPickListByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);

        return pickList.ToDto();
    }
}
