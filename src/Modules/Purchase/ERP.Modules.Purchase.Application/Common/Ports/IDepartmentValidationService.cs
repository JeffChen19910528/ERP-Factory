namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Validates a Department reference against the Organization module's own public REST API
/// (module-boundary-standard.md: never a direct repository/DbContext reference across modules),
/// mirroring Sales' ICustomerValidationService/IProductValidationService pattern. Sales itself accepts
/// DepartmentId unvalidated on SalesOrder/Quotation - Purchase Request is the first consumer to close
/// that gap for Department specifically.
/// </summary>
public interface IDepartmentValidationService
{
    Task<DepartmentValidationResult> GetAsync(Guid departmentId, CancellationToken cancellationToken = default);
}

public sealed record DepartmentValidationResult(bool Exists, bool IsActive);
