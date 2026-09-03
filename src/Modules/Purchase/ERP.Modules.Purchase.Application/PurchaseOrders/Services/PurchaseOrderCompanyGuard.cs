using ERP.SharedKernel.Exceptions;
using PurchaseOrderEntity = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Services;

/// <summary>
/// Every command/query that loads a PurchaseOrder by id alone must also verify it belongs to the caller's
/// Company - the same IDOR risk RfqCompanyGuard/SupplierQuotationCompanyGuard document and fix, applied here
/// from the start rather than found afterward. Throws EntityNotFoundException rather than a
/// Forbidden-style error - fail secure by not revealing that a record exists in another Company at all.
/// </summary>
public static class PurchaseOrderCompanyGuard
{
    public static void EnsureBelongsToCompany(this PurchaseOrderEntity order, Guid companyId)
    {
        if (order.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PurchaseOrder", order.Id);
        }
    }
}
