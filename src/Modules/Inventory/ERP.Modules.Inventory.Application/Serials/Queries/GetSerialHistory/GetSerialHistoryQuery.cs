using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.BuildingBlocks.Application.Queries;
using MediatR;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Queries.GetSerialHistory;

/// <summary>Serial Traceability / Serial History - every InventoryTransaction row whose own SerialNumbers
/// collection contains this Serial's SerialNumber, for the matching (CompanyId, ProductId), ordered by
/// TransactionDate.</summary>
public sealed record GetSerialHistoryQuery(Guid SerialId) : IQuery<IReadOnlyCollection<InventoryTransactionDto>>;

public interface ISerialHistoryReadStore
{
    Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string serialNumber, CancellationToken cancellationToken = default);
}

public sealed class GetSerialHistoryQueryHandler(ISerialRepository serialRepository, ISerialHistoryReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetSerialHistoryQuery, IReadOnlyCollection<InventoryTransactionDto>>
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> Handle(GetSerialHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);

        return await readStore.GetHistoryAsync(companyId, serial.ProductId, serial.SerialNumber, cancellationToken);
    }
}
