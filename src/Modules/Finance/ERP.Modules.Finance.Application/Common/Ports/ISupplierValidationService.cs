namespace ERP.Modules.Finance.Application.Common.Ports;

public sealed record SupplierValidationResult(bool Exists, bool IsActive, string? Name);

/// <summary>Finance-local copy of Purchase's own identically-shaped ISupplierValidationService - mirrors
/// ICurrencyValidationService's own "no shared library" pattern.</summary>
public interface ISupplierValidationService
{
    Task<SupplierValidationResult> GetAsync(Guid supplierId, CancellationToken cancellationToken = default);
}
