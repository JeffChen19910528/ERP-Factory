using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.BuildingBlocks.Application.Queries;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Queries.GetLotHistory;

/// <summary>Lot Traceability / Lot History - every InventoryTransaction row for this Lot's own (ProductId,
/// LotNumber), ordered by TransactionDate. Already covers Goods Receipt/Purchase Return/Cycle Count/Stock
/// Adjustment/Stock Transfer, since each already posts through IInventoryPostingService with its own
/// ReferenceType tag - no new integration code was required in any of those five features (see
/// docs/specifications/usecases/inventory/LotManagement.md's Business Rule 5).</summary>
public sealed record GetLotHistoryQuery(Guid LotId) : IQuery<IReadOnlyCollection<InventoryTransactionDto>>;

public interface ILotHistoryReadStore
{
    Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string lotNumber, CancellationToken cancellationToken = default);
}

public sealed class GetLotHistoryQueryHandler(ILotRepository lotRepository, ILotHistoryReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetLotHistoryQuery, IReadOnlyCollection<InventoryTransactionDto>>
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> Handle(GetLotHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);

        return await readStore.GetHistoryAsync(companyId, lot.ProductId, lot.LotNumber, cancellationToken);
    }
}
