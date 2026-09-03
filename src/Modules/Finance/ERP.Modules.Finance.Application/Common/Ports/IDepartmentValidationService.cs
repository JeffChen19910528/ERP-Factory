namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// Validates a Department reference against the Organization module's own public REST API
/// (module-boundary-standard.md: never a direct repository/DbContext reference across modules) - a
/// Finance-local copy of the exact port Purchase Request already established, not a shared-library
/// reference, per the same no-shared-library convention ICurrencyValidationService/IWorkflowService here
/// already follow. Budget Line's optional DepartmentId is this module's first consumer
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 3).
/// </summary>
public interface IDepartmentValidationService
{
    Task<DepartmentValidationResult> GetAsync(Guid departmentId, CancellationToken cancellationToken = default);
}

public sealed record DepartmentValidationResult(bool Exists, bool IsActive);
