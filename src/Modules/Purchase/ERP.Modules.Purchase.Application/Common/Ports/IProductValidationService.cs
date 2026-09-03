namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>Same rationale/pattern as Sales' own IProductValidationService - a separate local copy per the established no-shared-library convention (module-boundary-standard.md).</summary>
public interface IProductValidationService
{
    Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed record ProductValidationResult(bool Exists, bool IsActive, bool IsPurchasable);
