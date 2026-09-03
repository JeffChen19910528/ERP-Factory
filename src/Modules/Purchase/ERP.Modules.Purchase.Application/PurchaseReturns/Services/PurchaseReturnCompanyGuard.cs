using ERP.SharedKernel.Exceptions;
using PurchaseReturnEntity = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Services;

/// <summary>
/// Every command/query that loads a PurchaseReturn by id alone must also verify it belongs to the caller's
/// Company - the same IDOR risk RfqCompanyGuard/SupplierQuotationCompanyGuard/PurchaseOrderCompanyGuard/
/// GoodsReceiptCompanyGuard document and fix, applied here from the start.
/// </summary>
public static class PurchaseReturnCompanyGuard
{
    public static void EnsureBelongsToCompany(this PurchaseReturnEntity purchaseReturn, Guid companyId)
    {
        if (purchaseReturn.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PurchaseReturn", purchaseReturn.Id);
        }
    }
}
