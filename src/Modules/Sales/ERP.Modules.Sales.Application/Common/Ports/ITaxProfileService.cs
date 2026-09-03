namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Resolves a Tax Profile's existence and the rate effective on a given date, via the Tax module's
/// public REST API (GetById + GetRateAsOf, both built in Phase 2). Backs CreateSalesOrder.md's
/// "Tax Profile must exist" / "Validate Tax" rules and TaxCalculationService's rate lookup.
/// </summary>
public interface ITaxProfileService
{
    Task<TaxProfileValidationResult> GetAsync(Guid taxProfileId, CancellationToken cancellationToken = default);

    Task<decimal?> GetRateAsOfAsync(Guid taxProfileId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}

public sealed record TaxProfileValidationResult(bool Exists, bool IsActive);
