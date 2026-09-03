using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Inventory.Domain.CycleCounts;

/// <summary>Create-time input for one Cycle Count Task. SystemQuantity is resolved server-side by the
/// Application layer (reading the matching StockItem lot) before this is constructed - never a caller-
/// supplied input, so a counter cannot fabricate the "expected" baseline. See
/// docs/specifications/usecases/inventory/CycleCount.md's "System Quantity capture is at Create time"
/// rule.</summary>
public sealed record CycleCountTaskInput(Guid ProductId, string? LotNumber, string? BatchNumber, decimal SystemQuantity, string? Remark);

/// <summary>
/// Child entity. One item to physically count within a Cycle Count Plan, scoped to the Plan's single
/// Warehouse. Never mutates StockItem itself - RecordCount only stores what the counter observed and the
/// resulting Variance; the actual stock correction happens later, in the Application layer, via
/// IInventoryPostingService.PostAdjustmentAsync (see CycleCountPlan's own "never modify stock directly"
/// doc comment).
/// </summary>
public sealed class CycleCountTask : Entity<Guid>
{
    public Guid CycleCountPlanId { get; private set; }

    public Guid ProductId { get; private set; }

    public string? LotNumber { get; private set; }

    public string? BatchNumber { get; private set; }

    public decimal SystemQuantity { get; private set; }

    public decimal? CountedQuantity { get; private set; }

    public decimal? Variance { get; private set; }

    public CycleCountTaskStatus Status { get; private set; }

    public int RecountCount { get; private set; }

    public string? Remark { get; private set; }

    private CycleCountTask()
    {
    }

    internal CycleCountTask(Guid cycleCountPlanId, Guid productId, string? lotNumber, string? batchNumber, decimal systemQuantity, string? remark)
        : base(Guid.NewGuid())
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("CYCLE_COUNT_TASK_PRODUCT_REQUIRED", "Product is required.");
        }

        CycleCountPlanId = cycleCountPlanId;
        ProductId = productId;
        LotNumber = lotNumber;
        BatchNumber = batchNumber;
        SystemQuantity = systemQuantity;
        Remark = remark;
        Status = CycleCountTaskStatus.Pending;
        RecountCount = 0;
    }

    /// <summary>Only valid while Pending - a Task already Counted must go through RequestRecount first
    /// (CYCLE_COUNT_TASK_ALREADY_COUNTED). Variance is computed once, here, and never recomputed later even
    /// if SystemQuantity's real-world basis has since changed (SystemQuantity itself is immutable after
    /// Create).</summary>
    public void RecordCount(decimal countedQuantity, string? remark)
    {
        if (Status != CycleCountTaskStatus.Pending)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_TASK_ALREADY_COUNTED", "This Task has already been counted - request a recount before counting it again.");
        }

        if (countedQuantity < 0)
        {
            throw new DomainException("CYCLE_COUNT_TASK_QUANTITY_INVALID", "Counted quantity cannot be negative.");
        }

        CountedQuantity = countedQuantity;
        Variance = countedQuantity - SystemQuantity;
        Remark = remark ?? Remark;
        Status = CycleCountTaskStatus.Counted;
    }

    /// <summary>Only valid for a Task already Counted - resets it back to Pending so RecordCount can be
    /// called again, clearing the prior CountedQuantity/Variance and incrementing RecountCount as an audit
    /// trail of how many times this Task was re-examined.</summary>
    public void RequestRecount()
    {
        if (Status != CycleCountTaskStatus.Counted)
        {
            throw new BusinessRuleViolationException("CYCLE_COUNT_TASK_NOT_COUNTED", "Only a counted Task can be sent for recount.");
        }

        CountedQuantity = null;
        Variance = null;
        Status = CycleCountTaskStatus.Pending;
        RecountCount++;
    }
}
