using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Lots.Dtos;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Queries.GetLotAvailability;

/// <summary>Lot Availability - reads the matching StockItem row(s) for this Lot's own (ProductId,
/// LotNumber) across every Warehouse. A pure read projection; StockItem remains the sole source of truth
/// for quantity (see docs/specifications/usecases/inventory/LotManagement.md's "No duplication of Stock
/// Ledger data" rule).</summary>
public sealed record GetLotAvailabilityQuery(Guid LotId) : IQuery<LotAvailabilityDto>;

public interface ILotAvailabilityReadStore
{
    Task<LotAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default);
}

public sealed class GetLotAvailabilityQueryHandler(ILotRepository lotRepository, ILotAvailabilityReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetLotAvailabilityQuery, LotAvailabilityDto>
{
    public async Task<LotAvailabilityDto> Handle(GetLotAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);

        return await readStore.GetAvailabilityAsync(companyId, lot.ProductId, lot.LotNumber, cancellationToken);
    }
}
