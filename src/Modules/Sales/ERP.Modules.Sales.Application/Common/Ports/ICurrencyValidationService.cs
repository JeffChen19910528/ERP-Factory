namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>Validates a Currency reference against the Currency module's public REST API - backs
/// CreateSalesOrder.md's "Currency must be enabled" / "Validate Currency" rules.</summary>
public interface ICurrencyValidationService
{
    Task<CurrencyValidationResult> GetAsync(Guid currencyId, CancellationToken cancellationToken = default);
}

public sealed record CurrencyValidationResult(bool Exists, bool IsActive);
