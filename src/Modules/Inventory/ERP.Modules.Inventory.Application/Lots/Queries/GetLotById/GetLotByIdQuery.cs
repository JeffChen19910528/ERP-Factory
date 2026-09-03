using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Mapping;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Queries.GetLotById;

public sealed record GetLotByIdQuery(Guid LotId) : IQuery<LotDto>;

public sealed class GetLotByIdQueryHandler(ILotRepository lotRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetLotByIdQuery, LotDto>
{
    public async Task<LotDto> Handle(GetLotByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);

        return lot.ToDto();
    }
}
