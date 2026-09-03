namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>Generates the Company-scoped, unique "TXS-{Year}-{Sequence:D6}" Tax Settlement Number.</summary>
public interface ITaxSettlementNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
