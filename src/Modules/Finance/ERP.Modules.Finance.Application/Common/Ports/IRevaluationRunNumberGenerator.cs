namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>Generates the Company-scoped, unique "FXR-{Year}-{Sequence:D6}" Revaluation Run Number
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Domain Model) - the identical shape
/// IDepreciationRunNumberGenerator/IAssetNumberGenerator already use.</summary>
public interface IRevaluationRunNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
