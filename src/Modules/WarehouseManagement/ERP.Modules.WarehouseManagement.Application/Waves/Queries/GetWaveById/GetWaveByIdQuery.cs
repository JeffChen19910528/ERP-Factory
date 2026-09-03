using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Mapping;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveById;

public sealed record GetWaveByIdQuery(Guid WaveId) : IQuery<WaveDto>;

public sealed class GetWaveByIdQueryHandler(IWaveRepository waveRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetWaveByIdQuery, WaveDto>
{
    public async Task<WaveDto> Handle(GetWaveByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);

        return wave.ToDto();
    }
}
