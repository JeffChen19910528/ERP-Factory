using ERP.Modules.Inventory.Domain.Transactions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.Transactions;

/// <summary>
/// Aggregate Root. One immutable, append-only entry in the Inventory Stock Ledger - a Stock Movement and an
/// Inventory Transaction are the same concept here, not three separate aggregates (see
/// docs/specifications/usecases/inventory/StockLedgerFoundation.md's "Inventory Stock Ledger, Stock
/// Movement, and Inventory Transaction are one concept, not three" section). Never mutated after Create - a
/// correction is posted as a new, offsetting transaction, never an edit to this one, mirroring Currency's
/// own append-only CurrencyExchangeRate precedent. This aggregate never touches StockItem's own columns
/// directly - IInventoryPostingService (Application layer) orchestrates both.
/// </summary>
public sealed class InventoryTransaction : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<string> _serialNumbers = [];

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public InventoryTransactionType TransactionType { get; private set; }

    public InventoryTransactionDirection Direction { get; private set; }

    public decimal Quantity { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    /// <summary>Optional - the specific physical units this transaction covers, for Serial Number
    /// Management's own "Inventory Transactions reference Serial by business key" requirement (see
    /// docs/specifications/usecases/inventory/SerialNumberManagement.md). Plural, unlike LotNumber/
    /// BatchNumber, because one transaction can cover many serialized units at once. Never a foreign key -
    /// plain business-key strings, mirroring ReservationAllocation.SerialNumbers's own established
    /// shape.</summary>
    public IReadOnlyCollection<string> SerialNumbers => _serialNumbers.AsReadOnly();

    /// <summary>Optional - the monetary cost per unit for this movement, for Inventory Costing's own
    /// "Inventory Transaction is the source of truth" requirement (see
    /// docs/specifications/usecases/inventory/InventoryCosting.md). Only ever supplied on Direction.In
    /// transactions (Receipt, or an Adjustment that discovers new stock) - an Issue's cost is always derived
    /// by FIFO/Average consumption logic at Cost Recalculation time, never caller-supplied.</summary>
    public decimal? UnitCost { get; private set; }

    public DateOnly? ExpirationDate { get; private set; }

    public DateOnly TransactionDate { get; private set; }

    public string ReferenceType { get; private set; } = null!;

    public Guid ReferenceId { get; private set; }

    public string? Remark { get; private set; }

    private InventoryTransaction()
    {
    }

    private InventoryTransaction(
        Guid id, Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, InventoryTransactionType transactionType,
        InventoryTransactionDirection direction, decimal quantity, string? lotNumber, string? batchNumber,
        DateOnly? expirationDate, DateOnly transactionDate, string referenceType, Guid referenceId, string? remark,
        Guid createdBy, IReadOnlyCollection<string>? serialNumbers, decimal? unitCost)
        : base(id, tenantId, companyId)
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        TransactionType = transactionType;
        Direction = direction;
        Quantity = quantity;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        ExpirationDate = expirationDate;
        TransactionDate = transactionDate;
        ReferenceType = referenceType;
        ReferenceId = referenceId;
        Remark = remark;
        UnitCost = unitCost;
        if (serialNumbers is not null)
        {
            _serialNumbers.AddRange(serialNumbers);
        }

        MarkCreated(createdBy);
    }

    /// <summary>The one fully-implemented posting path this feature delivers - always Direction.In. Called
    /// exclusively by IInventoryPostingService.PostReceiptAsync, never directly by a command handler, so the
    /// StockItem side-effect and the ledger entry are always created together.</summary>
    public static InventoryTransaction CreateReceipt(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, decimal quantity, string? lotNumber,
        string? batchNumber, DateOnly? expirationDate, DateOnly transactionDate, string referenceType, Guid referenceId,
        string? remark, Guid createdBy, IReadOnlyCollection<string>? serialNumbers = null, decimal? unitCost = null)
    {
        Validate(quantity, referenceType, referenceId);

        var transaction = new InventoryTransaction(
            Guid.NewGuid(), tenantId, companyId, productId, warehouseId, InventoryTransactionType.Receipt,
            InventoryTransactionDirection.In, quantity, lotNumber, batchNumber, expirationDate, transactionDate,
            referenceType, referenceId, remark, createdBy, serialNumbers, unitCost);

        transaction.RaiseDomainEvent(new InventoryTransactionPosted(
            transaction.Id, tenantId, companyId, productId, warehouseId, transaction.TransactionType, transaction.Direction,
            quantity, referenceType, referenceId, transaction.UnitCost));

        return transaction;
    }

    /// <summary>Always Direction.Out - activated for Purchase Return's own "Return shall create Inventory
    /// Issue transactions" requirement (see docs/specifications/usecases/purchase/PurchaseReturn.md).
    /// Called exclusively by IInventoryPostingService.PostIssueAsync, mirrors CreateReceipt exactly (same
    /// Validate helper reused unchanged).</summary>
    public static InventoryTransaction CreateIssue(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, decimal quantity, string? lotNumber,
        string? batchNumber, DateOnly transactionDate, string referenceType, Guid referenceId, string? remark,
        Guid createdBy, IReadOnlyCollection<string>? serialNumbers = null)
    {
        Validate(quantity, referenceType, referenceId);

        var transaction = new InventoryTransaction(
            Guid.NewGuid(), tenantId, companyId, productId, warehouseId, InventoryTransactionType.Issue,
            InventoryTransactionDirection.Out, quantity, lotNumber, batchNumber, expirationDate: null, transactionDate,
            referenceType, referenceId, remark, createdBy, serialNumbers, unitCost: null);

        transaction.RaiseDomainEvent(new InventoryTransactionPosted(
            transaction.Id, tenantId, companyId, productId, warehouseId, transaction.TransactionType, transaction.Direction,
            quantity, referenceType, referenceId, transaction.UnitCost));

        return transaction;
    }

    /// <summary>Direction is caller-supplied (unlike CreateReceipt/CreateIssue, which are each always one
    /// fixed direction) - a Cycle Count variance can be a surplus (In) or a shortage (Out). Activated for
    /// Cycle Count's own "Adjustment Proposal" requirement (see
    /// docs/specifications/usecases/inventory/CycleCount.md). Called exclusively by
    /// IInventoryPostingService.PostAdjustmentAsync, mirrors CreateReceipt/CreateIssue exactly (same Validate
    /// helper reused unchanged). Gained its own batchNumber parameter in the Batch Management sprint (see
    /// docs/specifications/usecases/inventory/BatchManagement.md) - "Inventory Transactions reference Batch
    /// by business key" was only partially true before then (Receipt already carried it; Issue/Adjustment
    /// never did).</summary>
    public static InventoryTransaction CreateAdjustment(
        Guid tenantId, Guid companyId, Guid productId, Guid warehouseId, decimal quantity, string? lotNumber,
        string? batchNumber, InventoryTransactionDirection direction, DateOnly transactionDate, string referenceType,
        Guid referenceId, string? remark, Guid createdBy, IReadOnlyCollection<string>? serialNumbers = null,
        decimal? unitCost = null)
    {
        Validate(quantity, referenceType, referenceId);

        var transaction = new InventoryTransaction(
            Guid.NewGuid(), tenantId, companyId, productId, warehouseId, InventoryTransactionType.Adjustment,
            direction, quantity, lotNumber, batchNumber, expirationDate: null, transactionDate, referenceType,
            referenceId, remark, createdBy, serialNumbers, unitCost);

        transaction.RaiseDomainEvent(new InventoryTransactionPosted(
            transaction.Id, tenantId, companyId, productId, warehouseId, transaction.TransactionType, transaction.Direction,
            quantity, referenceType, referenceId, transaction.UnitCost));

        return transaction;
    }

    private static void Validate(decimal quantity, string referenceType, Guid referenceId)
    {
        if (quantity <= 0)
        {
            throw new DomainException("INVENTORY_TRANSACTION_QUANTITY_INVALID", "Transaction quantity must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(referenceType))
        {
            throw new DomainException("INVENTORY_TRANSACTION_REFERENCE_TYPE_REQUIRED", "A source document Reference Type is required.");
        }

        if (referenceId == Guid.Empty)
        {
            throw new DomainException("INVENTORY_TRANSACTION_REFERENCE_ID_REQUIRED", "A source document Reference Id is required.");
        }
    }
}
