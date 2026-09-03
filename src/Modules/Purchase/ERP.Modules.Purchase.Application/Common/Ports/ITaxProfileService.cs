namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>Same rationale/pattern as Sales' own ITaxProfileService - a separate local copy per the
/// established no-shared-library convention (module-boundary-standard.md). Resolves a Tax Profile's
/// existence and the rate effective on a given date, via the Tax module's public REST API.</summary>
public interface ITaxProfileService
{
    Task<TaxProfileValidationResult> GetAsync(Guid taxProfileId, CancellationToken cancellationToken = default);

    Task<decimal?> GetRateAsOfAsync(Guid taxProfileId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}

public sealed record TaxProfileValidationResult(bool Exists, bool IsActive);
