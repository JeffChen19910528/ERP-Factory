using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinAvailability;

/// <summary>Status-derived only (Business Rule 6, docs/specifications/usecases/warehouse/
/// BinLocationManagement.md) - see Bin.IsAvailable's own doc comment for why a quantity-aware definition is
/// deferred until Inventory references Bin.</summary>
public sealed record GetBinAvailabilityQuery(Guid BinId) : IQuery<BinAvailabilityDto>;

public sealed class GetBinAvailabilityQueryHandler(IBinRepository binRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBinAvailabilityQuery, BinAvailabilityDto>
{
    public async Task<BinAvailabilityDto> Handle(GetBinAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);

        return new BinAvailabilityDto(bin.Id, bin.Status.ToString(), bin.IsAvailable);
    }
}
