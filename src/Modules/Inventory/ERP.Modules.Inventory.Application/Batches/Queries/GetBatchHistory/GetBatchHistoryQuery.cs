using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.BuildingBlocks.Application.Queries;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Queries.GetBatchHistory;

/// <summary>Batch Traceability / Batch History - every InventoryTransaction row for this Batch's own
/// (ProductId, BatchNumber), ordered by TransactionDate. Already covers Goods Receipt/Purchase Return/
/// Cycle Count/Stock Adjustment/Stock Transfer, since each already posts through IInventoryPostingService
/// with its own ReferenceType tag.</summary>
public sealed record GetBatchHistoryQuery(Guid BatchId) : IQuery<IReadOnlyCollection<InventoryTransactionDto>>;

public interface IBatchHistoryReadStore
{
    Task<IReadOnlyCollection<InventoryTransactionDto>> GetHistoryAsync(
        Guid companyId, Guid productId, string batchNumber, CancellationToken cancellationToken = default);
}

public sealed class GetBatchHistoryQueryHandler(IBatchRepository batchRepository, IBatchHistoryReadStore readStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetBatchHistoryQuery, IReadOnlyCollection<InventoryTransactionDto>>
{
    public async Task<IReadOnlyCollection<InventoryTransactionDto>> Handle(GetBatchHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);

        return await readStore.GetHistoryAsync(companyId, batch.ProductId, batch.BatchNumber, cancellationToken);
    }
}
