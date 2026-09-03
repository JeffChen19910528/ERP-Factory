namespace ERP.Modules.Inventory.Application.CycleCounts.Services;

/// <summary>Generates the next Cycle Count Plan Code for a Company - "CC-", the same in-module,
/// Serializable-isolation numbering pattern every Purchase document already established (no shared
/// Document Number module exists yet; flagged as the same carried-forward duplication technical debt).</summary>
public interface ICycleCountNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
