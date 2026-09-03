namespace ERP.Modules.Inventory.Application.Common.Ports;

/// <summary>Same rationale/pattern as Purchase's and Sales' own ICurrencyValidationService - a separate
/// local copy per the established no-shared-library convention (module-boundary-standard.md). Introduced for
/// Phase 5.8 Inventory Finance Readiness's currency-aware CostingPolicy/CostLayer/CostAdjustment.</summary>
public interface ICurrencyValidationService
{
    Task<CurrencyValidationResult> GetAsync(Guid currencyId, CancellationToken cancellationToken = default);
}

public sealed record CurrencyValidationResult(bool Exists, bool IsActive);
