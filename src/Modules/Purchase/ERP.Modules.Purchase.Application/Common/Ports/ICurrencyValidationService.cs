namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>Same rationale/pattern as Sales' own ICurrencyValidationService - a separate local copy per the
/// established no-shared-library convention (module-boundary-standard.md).</summary>
public interface ICurrencyValidationService
{
    Task<CurrencyValidationResult> GetAsync(Guid currencyId, CancellationToken cancellationToken = default);
}

public sealed record CurrencyValidationResult(bool Exists, bool IsActive);
