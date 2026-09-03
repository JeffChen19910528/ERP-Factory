namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// A thin, same-module, same-schema read (not an HTTP hop) over Posted+Adjusted DepreciationSchedulePeriod
/// rows for one FixedAsset as of a given date - the exact port FixedAssetPostingService.PostDisposalAsync's
/// own additive enhancement calls to net Accumulated Depreciation out of Disposal book value
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Integration Points). An Asset with no
/// Depreciation Schedule at all returns 0, never throws - full backward compatibility with every
/// already-shipped Fixed Asset Disposal test.
///
/// companyId is required and enforced by the query itself (not left to caller discipline) - every other
/// Finance repository read in this module scopes by CompanyId, and this port is the one query in the
/// Depreciation sprint that originally departed from that convention (security review finding, 2026-08-28).
/// </summary>
public interface IAccumulatedDepreciationQuery
{
    Task<decimal> GetAsOfAsync(Guid companyId, Guid fixedAssetId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}
