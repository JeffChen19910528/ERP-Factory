namespace ERP.Modules.WarehouseManagement.Domain.Waves;

public interface IWaveRepository
{
    Task<Wave?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Every PickListId currently a member of a Company's own Draft or Released Wave (Business Rule
    /// 3, docs/specifications/usecases/warehouse/WavePicking.md) - used by both Manual Create's own
    /// eligibility check and Automatic Wave Generation's own selection query. A Cancelled or Completed Wave's
    /// own membership no longer blocks a new Wave from claiming the same Pick List.</summary>
    Task<IReadOnlyCollection<Guid>> GetActiveMemberPickListIdsAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>Resolves the owning Wave for a member PickListId, regardless of that Wave's own Status - used
    /// by WaveCompletionEventHandler, whose only correlation key (PickListCompleted.PickListId) is a member's
    /// Id, not the Wave's own header Id (Business Rule 7).</summary>
    Task<Wave?> GetByMemberPickListIdAsync(Guid pickListId, CancellationToken cancellationToken = default);

    void Add(Wave wave);

    void Update(Wave wave);
}
