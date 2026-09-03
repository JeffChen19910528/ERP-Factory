using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using ERP.Modules.WarehouseManagement.Application.Bins.Mapping;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinById;

public sealed record GetBinByIdQuery(Guid BinId) : IQuery<BinDto>;

public sealed class GetBinByIdQueryHandler(IBinRepository binRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBinByIdQuery, BinDto>
{
    public async Task<BinDto> Handle(GetBinByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);

        return bin.ToDto();
    }
}
