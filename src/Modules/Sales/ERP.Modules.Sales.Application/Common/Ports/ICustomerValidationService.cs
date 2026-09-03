namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Closes the Phase 2 documented gap ("no cross-module existence validation... should be closed
/// before Sales/Purchase start relying on this data" - src/Modules/MasterData/PriceList/README.md).
/// Implemented in Infrastructure as an HTTP call to the Customer module's own public REST API
/// (module-boundary-standard.md: never a direct repository/DbContext reference across modules),
/// mirroring Identity's HttpUserPermissionResolver pattern from Phase 1.
/// </summary>
public interface ICustomerValidationService
{
    Task<CustomerValidationResult> GetAsync(Guid customerId, CancellationToken cancellationToken = default);
}

/// <summary>Category (Standard/VIP/Government/Distributor/Internal/Cash/Prepaid, per Customer.CustomerCategory)
/// is used by DiscountPolicyEvaluator to key the discount ceiling per docs/rules/sales/discount.rule.md.</summary>
public sealed record CustomerValidationResult(bool Exists, bool IsActive, string? Category = null);
