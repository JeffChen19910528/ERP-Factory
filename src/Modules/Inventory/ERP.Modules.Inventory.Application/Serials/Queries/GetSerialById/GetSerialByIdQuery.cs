using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Mapping;
using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Queries.GetSerialById;

public sealed record GetSerialByIdQuery(Guid SerialId) : IQuery<SerialDto>;

public sealed class GetSerialByIdQueryHandler(ISerialRepository serialRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetSerialByIdQuery, SerialDto>
{
    public async Task<SerialDto> Handle(GetSerialByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);

        return serial.ToDto();
    }
}
