namespace ERP.Modules.Finance.Application.Common.Ports;

public sealed record CustomerValidationResult(bool Exists, bool IsActive, string? Category);

/// <summary>Finance-local copy of Sales' own identically-shaped ICustomerValidationService - mirrors
/// ISupplierValidationService's own "no shared library" pattern.</summary>
public interface ICustomerValidationService
{
    Task<CustomerValidationResult> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
}
