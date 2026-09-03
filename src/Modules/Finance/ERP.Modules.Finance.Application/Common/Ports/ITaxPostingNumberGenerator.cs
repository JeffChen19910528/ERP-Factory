namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>Generates the Company-scoped, unique "TXP-{Year}-{Sequence:D6}" Tax Posting Number - the identical
/// shape IRevaluationRunNumberGenerator already uses.</summary>
public interface ITaxPostingNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
