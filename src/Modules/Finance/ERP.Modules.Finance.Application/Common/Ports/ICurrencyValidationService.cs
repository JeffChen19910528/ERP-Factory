namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>Finance's own module-local copy, identical shape to Purchase's/Sales'/Inventory's own existing
/// copies (module-boundary-standard.md - no shared library reference).</summary>
public interface ICurrencyValidationService
{
    Task<CurrencyValidationResult> GetAsync(Guid currencyId, CancellationToken cancellationToken = default);
}

public sealed record CurrencyValidationResult(bool Exists, bool IsActive);
