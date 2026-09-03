namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// Finance's read-only port over the Currency module's own already-public rate lookup
/// (`GET /api/v1/master/currencies/{id}/exchange-rate?asOfDate=`, backed by
/// `Currency.GetRateAsOf` - "the most recent rate effective on or before the given date").
///
/// Exchange Difference Management defines NO exchange-rate master data of its own (docs/specifications/
/// usecases/finance/ExchangeDifferenceManagement.md, Business Rule 6). This is a module-local port called over
/// HTTP, never a shared library and never a direct repository reference into MasterData
/// (module-boundary-standard.md), exactly like Finance's own ICurrencyValidationService.
///
/// Returns null - never a fabricated 1.0 and never a zero - when no rate is effective on or before the
/// requested date, or when the Currency module is unreachable. Callers surface that as an explicit
/// EXCHANGE_RATE_NOT_AVAILABLE skip (Business Rule 7).
/// </summary>
public interface IExchangeRateService
{
    Task<decimal?> GetRateAsOfAsync(Guid currencyId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}
