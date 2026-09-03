namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// Generates "DEP-{Year}-{Sequence:D6}" in-module, mirroring IAssetNumberGenerator exactly
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model).
/// </summary>
public interface IDepreciationRunNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
