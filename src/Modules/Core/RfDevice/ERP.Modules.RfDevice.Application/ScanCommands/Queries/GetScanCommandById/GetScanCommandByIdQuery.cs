using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
using ERP.Modules.RfDevice.Application.ScanCommands.Mapping;
using ERP.Modules.RfDevice.Application.ScanCommands.Services;
using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Queries.GetScanCommandById;

public sealed record GetScanCommandByIdQuery(Guid RfScanCommandId) : IQuery<RfScanCommandDto>;

public sealed class GetScanCommandByIdQueryHandler(IRfScanCommandRepository scanCommandRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetScanCommandByIdQuery, RfScanCommandDto>
{
    public async Task<RfScanCommandDto> Handle(GetScanCommandByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var command = await scanCommandRepository.GetByIdAsync(request.RfScanCommandId, cancellationToken)
            ?? throw new EntityNotFoundException("RfScanCommand", request.RfScanCommandId);

        command.EnsureBelongsToCompany(companyId);

        return command.ToDto();
    }
}
