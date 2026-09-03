using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Queries.GetSerialAvailability;

/// <summary>Serial Availability - unlike Lot/Batch, StockItem has no per-serial row to read; this is
/// derived from net In/Out quantity across InventoryTransaction rows whose own SerialNumbers contains this
/// Serial, cross-referenced against ReservationAllocation.SerialNumbers for reservation status (see
/// docs/specifications/usecases/inventory/SerialNumberManagement.md's Business Rule 7).</summary>
public sealed record GetSerialAvailabilityQuery(Guid SerialId) : IQuery<SerialAvailabilityDto>;

public interface ISerialAvailabilityReadStore
{
    Task<SerialAvailabilityDto> GetAvailabilityAsync(Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default);
}

public sealed class GetSerialAvailabilityQueryHandler(ISerialRepository serialRepository, ISerialAvailabilityReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetSerialAvailabilityQuery, SerialAvailabilityDto>
{
    public async Task<SerialAvailabilityDto> Handle(GetSerialAvailabilityQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);

        return await readStore.GetAvailabilityAsync(companyId, serial.ProductId, serial.SerialNumber, cancellationToken);
    }
}
