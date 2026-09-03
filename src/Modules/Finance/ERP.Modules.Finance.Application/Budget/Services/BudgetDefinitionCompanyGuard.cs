using ERP.SharedKernel.Exceptions;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;

namespace ERP.Modules.Finance.Application.Budget.Services;

/// <summary>
/// Cross-company isolation for Budget, applied by every load-by-id handler in this feature - written in from
/// the start rather than added after a security-review finding, per the lesson Supplier Quotation's own spec
/// recorded (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 12). A cross-company id
/// is reported as Not Found, never Forbidden, so the endpoint leaks no existence information.
/// </summary>
public static class BudgetDefinitionCompanyGuard
{
    public static void EnsureBelongsToCompany(this BudgetDefinitionAggregate definition, Guid companyId)
    {
        if (definition.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BudgetDefinition", definition.Id);
        }
    }
}
