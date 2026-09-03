using ERP.Modules.Inventory.Domain.Transactions;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using InventoryTransactionAggregate = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;
using StockItemAggregate = global::ERP.Modules.Inventory.Domain.Stock.StockItem;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;
using SharedInventoryTransactionPosted = global::ERP.BuildingBlocks.Application.Inventory.InventoryTransactionPosted;

namespace ERP.Modules.Inventory.Application.Transactions.Services;

/// <summary>
/// Loads or creates the matching lot-scoped StockItem and posts one InventoryTransaction in the same
/// SaveChangesAsync - both aggregates are owned by Inventory, relaxing "one aggregate, one transaction"
/// only within this module, the same precedent already accepted for Reservation's own
/// ReserveInventoryCommandHandler (see module README).
///
/// <paramref name="publisher"/> is optional (defaults to null, meaning "publish nothing") purely so every
/// existing test call site that constructs this service with 3 positional arguments keeps compiling
/// unchanged - dependency injection always supplies the real IPublisher in production. After each
/// SaveChangesAsync, additionally publishes the shared, cross-module
/// ERP.BuildingBlocks.Application.Inventory.InventoryTransactionPosted notification (General Ledger's own
/// Business Rule 10, docs/specifications/usecases/finance/GeneralLedger.md) alongside the unchanged internal
/// domain event InventoryTransaction.CreateReceipt/CreateIssue/CreateAdjustment already raise - purely
/// additive, never a replacement.
/// </summary>
public sealed class InventoryPostingService(
    IInventoryTransactionRepository transactionRepository, IStockItemRepository stockItemRepository, IUnitOfWork unitOfWork,
    IPublisher? publisher = null)
    : IInventoryPostingService
{
    public async Task<Guid> PostReceiptAsync(PostReceiptRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await transactionRepository.GetByReferenceAsync(
            request.CompanyId, request.ReferenceType, request.ReferenceId, request.ProductId, request.WarehouseId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var matchingLot = await stockItemRepository.GetByLotAsync(request.CompanyId, request.ProductId, request.WarehouseId, request.LotNumber, cancellationToken);

        if (matchingLot is null)
        {
            var newLot = StockItemAggregate.Receive(
                request.TenantId, request.CompanyId, request.ProductId, request.WarehouseId, request.LotNumber,
                request.BatchNumber, request.ExpirationDate, request.TransactionDate, request.Quantity, request.ActorId);
            stockItemRepository.Add(newLot);
        }
        else
        {
            matchingLot.AdjustOnHand(request.Quantity, request.ActorId);
            stockItemRepository.Update(matchingLot);
        }

        var transaction = InventoryTransactionAggregate.CreateReceipt(
            request.TenantId, request.CompanyId, request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber,
            request.BatchNumber, request.ExpirationDate, request.TransactionDate, request.ReferenceType, request.ReferenceId,
            request.Remark, request.ActorId, request.SerialNumbers, request.UnitCost);

        transactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PublishSharedTransactionPostedAsync(transaction, cancellationToken);

        return transaction.Id;
    }

    /// <summary>
    /// Activated for Purchase Return's own "Return shall create Inventory Issue transactions" requirement
    /// (see docs/specifications/usecases/purchase/PurchaseReturn.md's "Architecture Notes" section) - the
    /// caller already knows exactly which lot to decrease (copied from the original Receipt), so this never
    /// needs a FIFO/FEFO selection algorithm the way allocation does. Idempotent by the same
    /// (ReferenceType, ReferenceId, ProductId, WarehouseId) key as PostReceiptAsync. Reuses
    /// StockItem.AdjustOnHand unchanged (with a negative delta) - the exact same method Receipt's own
    /// "existing lot" path already calls - no new StockItem domain method was introduced. The existing
    /// reservation-fulfillment StockItem.Issue path (used by Shipment) is a distinct, unaffected capability.
    /// </summary>
    public async Task<Guid> PostIssueAsync(PostIssueRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await transactionRepository.GetByReferenceAsync(
            request.CompanyId, request.ReferenceType, request.ReferenceId, request.ProductId, request.WarehouseId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var matchingLot = await stockItemRepository.GetByLotAsync(request.CompanyId, request.ProductId, request.WarehouseId, request.LotNumber, cancellationToken)
            ?? throw new DomainException("STOCK_LOT_NOT_FOUND", $"No stock lot found for Product '{request.ProductId}' at Warehouse '{request.WarehouseId}' to issue against.");

        if (request.Quantity > matchingLot.OnHandQuantity)
        {
            throw new BusinessRuleViolationException(
                "INSUFFICIENT_ON_HAND_FOR_ISSUE",
                $"Only {matchingLot.OnHandQuantity} is on hand for Product '{request.ProductId}' at this lot/warehouse; {request.Quantity} was requested for issue.");
        }

        matchingLot.AdjustOnHand(-request.Quantity, request.ActorId);
        stockItemRepository.Update(matchingLot);

        var transaction = InventoryTransactionAggregate.CreateIssue(
            request.TenantId, request.CompanyId, request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber,
            request.BatchNumber, request.TransactionDate, request.ReferenceType, request.ReferenceId, request.Remark, request.ActorId,
            request.SerialNumbers);

        transactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PublishSharedTransactionPostedAsync(transaction, cancellationToken);

        return transaction.Id;
    }

    /// <summary>
    /// Activated for Cycle Count's own "Adjustment Proposal" requirement (see
    /// docs/specifications/usecases/inventory/CycleCount.md's "Inventory Posting Service activation" section).
    /// Direction.In reuses the exact same "existing lot vs. new lot" branch PostReceiptAsync already has (a
    /// Cycle Count can discover stock in a lot the ledger never knew about); Direction.Out reuses PostIssueAsync's
    /// "must already exist, must have sufficient OnHand" guard shape. No new StockItem domain method is
    /// introduced - Receive/AdjustOnHand are reused completely unchanged, continuing the precedent both prior
    /// activations already set.
    /// </summary>
    public async Task<Guid> PostAdjustmentAsync(PostAdjustmentRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await transactionRepository.GetByReferenceAsync(
            request.CompanyId, request.ReferenceType, request.ReferenceId, request.ProductId, request.WarehouseId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var matchingLot = await stockItemRepository.GetByLotAsync(request.CompanyId, request.ProductId, request.WarehouseId, request.LotNumber, cancellationToken);

        if (request.Direction == InventoryTransactionDirection.In)
        {
            if (matchingLot is null)
            {
                var newLot = StockItemAggregate.Receive(
                    request.TenantId, request.CompanyId, request.ProductId, request.WarehouseId, request.LotNumber,
                    batchNumber: null, expirationDate: null, request.TransactionDate, request.Quantity, request.ActorId);
                stockItemRepository.Add(newLot);
            }
            else
            {
                matchingLot.AdjustOnHand(request.Quantity, request.ActorId);
                stockItemRepository.Update(matchingLot);
            }
        }
        else
        {
            if (matchingLot is null)
            {
                throw new DomainException("STOCK_LOT_NOT_FOUND", $"No stock lot found for Product '{request.ProductId}' at Warehouse '{request.WarehouseId}' to adjust.");
            }

            if (request.Quantity > matchingLot.OnHandQuantity)
            {
                throw new BusinessRuleViolationException(
                    "INSUFFICIENT_ON_HAND_FOR_ADJUSTMENT",
                    $"Only {matchingLot.OnHandQuantity} is on hand for Product '{request.ProductId}' at this lot/warehouse; a decrease of {request.Quantity} was requested.");
            }

            matchingLot.AdjustOnHand(-request.Quantity, request.ActorId);
            stockItemRepository.Update(matchingLot);
        }

        var transaction = InventoryTransactionAggregate.CreateAdjustment(
            request.TenantId, request.CompanyId, request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber,
            request.BatchNumber, request.Direction, request.TransactionDate, request.ReferenceType, request.ReferenceId, request.Remark, request.ActorId,
            request.SerialNumbers, request.UnitCost);

        transactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await PublishSharedTransactionPostedAsync(transaction, cancellationToken);

        return transaction.Id;
    }

    /// <summary>Additive, General Ledger-facing mirror publish (see class-level doc comment) - a no-op when
    /// no IPublisher was supplied (test call sites constructing this service with 3 positional arguments).</summary>
    private Task PublishSharedTransactionPostedAsync(InventoryTransactionAggregate transaction, CancellationToken cancellationToken)
    {
        if (publisher is null)
        {
            return Task.CompletedTask;
        }

        return publisher.Publish(
            new SharedInventoryTransactionPosted(
                transaction.Id, transaction.TenantId, transaction.CompanyId, transaction.ProductId, transaction.WarehouseId,
                transaction.TransactionType.ToString(), transaction.Direction.ToString(), transaction.Quantity, transaction.ReferenceType,
                transaction.ReferenceId, transaction.UnitCost),
            cancellationToken);
    }
}
