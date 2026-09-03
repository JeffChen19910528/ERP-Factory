using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.Devices.Dtos;
using ERP.Modules.RfDevice.Application.Devices.Mapping;
using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Queries.GetDeviceById;

public sealed record GetDeviceByIdQuery(Guid RfDeviceId) : IQuery<RfDeviceDto>;

public sealed class GetDeviceByIdQueryHandler(IRfDeviceRepository deviceRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetDeviceByIdQuery, RfDeviceDto>
{
    public async Task<RfDeviceDto> Handle(GetDeviceByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var device = await deviceRepository.GetByIdAsync(request.RfDeviceId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDevice", request.RfDeviceId);

        device.EnsureBelongsToCompany(companyId);

        return device.ToDto();
    }
}
