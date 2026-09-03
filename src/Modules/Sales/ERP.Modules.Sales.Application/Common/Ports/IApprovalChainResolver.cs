using ERP.Modules.Sales.Domain.SalesOrderApprovals;

namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>Everything the chain-resolution decision needs to know about the order being submitted -
/// Amount/Department/Company/Customer routing per this feature's "Dynamic Approval Chain" requirement.</summary>
public sealed record ApprovalChainContext(Guid CompanyId, Guid? DepartmentId, decimal TotalAmount, string? CustomerCategory);

/// <summary>
/// Resolves the ordered, leveled list of approval steps for one Sales Order - the "configurable,
/// metadata-driven, never hardcoded" approval routing this feature requires (Department Approval,
/// Amount Approval, Company Approval, Role Approval, Dynamic Approval Chain). Registered behind this
/// interface (not called as a static method) so a real Metadata/Rule Engine module can replace
/// `DefaultApprovalChainResolver` later without touching any command handler - same pattern as
/// `IDiscountPolicyEvaluator` from the Sales Order feature.
/// </summary>
public interface IApprovalChainResolver
{
    IReadOnlyCollection<ApprovalStepDefinition> Resolve(ApprovalChainContext context);
}
