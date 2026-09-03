namespace ERP.Modules.Inventory.Domain.CycleCounts;

/// <summary>Never a boolean flag. Only two states - a Recount simply resets Counted back to Pending (see
/// CycleCountTask.RequestRecount) rather than introducing a third "RecountRequested" state, avoiding an
/// unrequested extra state.</summary>
public enum CycleCountTaskStatus
{
    Pending = 0,
    Counted = 1
}
