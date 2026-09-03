namespace ERP.Modules.Inventory.Application.Common.Ports;

/// <summary>Validates a Product reference against the Product module's own public REST API - the same
/// HTTP-validation pattern established across every module since Phase 3 (module-boundary-standard.md:
/// never a direct repository/DbContext reference across modules).</summary>
public interface IProductValidationService
{
    Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed record ProductValidationResult(bool Exists, bool IsActive);
