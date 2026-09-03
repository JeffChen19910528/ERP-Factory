using ERP.Modules.WarehouseManagement.Domain.Waves.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.WarehouseManagement.Domain.Waves;

/// <summary>
/// Aggregate Root. A pure grouping-and-release layer over already-existing Pick Lists (docs/specifications/
/// usecases/warehouse/WavePicking.md) - Wave Picking never touches a PickListLine, never calls Inventory, and
/// never duplicates any state Picking already owns; it only decides when and as what group a set of Pick
/// Lists becomes visible/prioritized to the floor, and tracks that group's own release lifecycle.
///
/// Wave Creation has two paths sharing this one factory (Business Rule 2): Manual Wave Generation supplies
/// the exact PickListId list; Automatic Wave Generation (GenerateWaveCommandHandler) selects eligible Pick
/// Lists itself, then calls this exact same factory. Cross-aggregate eligibility checks (Business Rule 3 -
/// PickList existence/Company/Status/WarehouseId/prior-Wave-membership) are the Application layer's own
/// responsibility, performed once before this factory is called - this factory only guards its own
/// structural invariants (at least one member, a WarehouseId), mirroring PickList.Create's identical split.
/// </summary>
public sealed class Wave : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<WaveLine> _lines = [];

    public Guid WarehouseId { get; private set; }

    public WavePriority Priority { get; private set; }

    public WaveStatus Status { get; private set; }

    public string? Remark { get; private set; }

    public IReadOnlyCollection<WaveLine> Lines => _lines.AsReadOnly();

    private Wave()
    {
    }

    private Wave(Guid id, Guid tenantId, Guid companyId, Guid warehouseId, WavePriority priority, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        WarehouseId = warehouseId;
        Priority = priority;
        Status = WaveStatus.Draft;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static Wave Create(
        Guid tenantId, Guid companyId, Guid warehouseId, WavePriority priority, string? remark,
        IReadOnlyCollection<WaveLineInput> members, Guid createdBy)
    {
        if (warehouseId == Guid.Empty)
        {
            throw new DomainException("WAVE_WAREHOUSE_REQUIRED", "A Warehouse is required.");
        }

        if (members.Count == 0)
        {
            throw new BusinessRuleViolationException("WAVE_NO_MEMBERS", "A Wave requires at least one member Pick List.");
        }

        var wave = new Wave(Guid.NewGuid(), tenantId, companyId, warehouseId, priority, remark?.Trim(), createdBy);

        foreach (var member in members)
        {
            wave._lines.Add(new WaveLine(member.PickListId, member.ShipmentId));
        }

        wave.RaiseDomainEvent(new WaveCreated(wave.Id, tenantId, companyId, warehouseId, wave._lines.Count));

        return wave;
    }

    /// <summary>Changeable any time before a terminal Status - mirrors WarehouseTask.ChangePriority's own
    /// "changeable pre-terminal" rule (Business Rule 4). Descriptive/informational only - never written back
    /// to any member PickList's or WarehouseTask's own independent Priority field.</summary>
    public void ChangePriority(WavePriority newPriority, Guid actorId)
    {
        EnsureNotTerminal();

        if (Priority == newPriority)
        {
            return;
        }

        var previous = Priority;
        Priority = newPriority;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WavePriorityChanged(Id, previous, newPriority));
    }

    /// <summary>Requires Status == Draft (Business Rule 6). Zero side effect on any member PickList/
    /// WarehouseTask - purely a visibility/coordination signal the Warehouse Staff's own picking workflow
    /// observes by querying the Wave, not something Wave Picking enforces or triggers.</summary>
    public void Release(Guid actorId)
    {
        if (Status != WaveStatus.Draft)
        {
            throw new BusinessRuleViolationException("WAVE_INVALID_TRANSITION", "Only a Draft Wave can be released.");
        }

        Status = WaveStatus.Released;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WaveReleased(Id));
    }

    /// <summary>Never a direct command (Business Rule 7) - called only by WaveCompletionEventHandler once
    /// every member Pick List has independently reached Completed. Requires Status == Released.</summary>
    public void Complete(Guid actorId)
    {
        if (Status != WaveStatus.Released)
        {
            throw new BusinessRuleViolationException("WAVE_INVALID_TRANSITION", "Only a Released Wave can be completed.");
        }

        Status = WaveStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WaveCompleted(Id));
    }

    /// <summary>Available from Draft or Released - any non-terminal state (Business Rule 8). Never cascades
    /// to member Pick Lists - Picking remains independently responsible for its own CancelPickList action.</summary>
    public void Cancel(Guid actorId)
    {
        EnsureNotTerminal();

        Status = WaveStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new WaveCancelled(Id));
    }

    private void EnsureNotTerminal()
    {
        if (Status is WaveStatus.Completed or WaveStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("WAVE_INVALID_TRANSITION", "A Completed or Cancelled Wave can no longer be modified.");
        }
    }
}
