namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// Generates "FA-{Year}-{Sequence:D6}" in-module - no shared Document Number module exists in this platform,
/// the same documented decision RFQ's own numbering already made (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Business Rule 1).
/// </summary>
public interface IAssetNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
