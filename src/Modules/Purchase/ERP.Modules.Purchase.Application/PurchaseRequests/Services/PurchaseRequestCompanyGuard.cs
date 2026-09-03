using ERP.SharedKernel.Exceptions;
using PurchaseRequestEntity = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Services;

/// <summary>
/// Every command/query that loads a PurchaseRequest by id alone must also verify it belongs to the caller's
/// Company - the same IDOR risk RfqCompanyGuard/SupplierQuotationCompanyGuard/PurchaseOrderCompanyGuard/
/// GoodsReceiptCompanyGuard/PurchaseReturnCompanyGuard document and fix. RfqCompanyGuard's own doc comment
/// explicitly flagged that "the same load-by-id-only pattern exists on Purchase Request's own handlers
/// today" as an inherited gap out of that feature's scope - closed here (Phase 4.1 Purchase Security
/// Hotfix, per the Purchase Module Acceptance Review's Critical finding). Throws EntityNotFoundException
/// rather than a Forbidden-style error - fail secure by not revealing that a record exists in another
/// Company at all.
/// </summary>
public static class PurchaseRequestCompanyGuard
{
    public static void EnsureBelongsToCompany(this PurchaseRequestEntity purchaseRequest, Guid companyId)
    {
        if (purchaseRequest.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PurchaseRequest", purchaseRequest.Id);
        }
    }
}
