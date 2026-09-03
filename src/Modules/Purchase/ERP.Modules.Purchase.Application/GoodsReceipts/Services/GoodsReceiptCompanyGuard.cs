using ERP.SharedKernel.Exceptions;
using GoodsReceiptEntity = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Services;

/// <summary>
/// Every command/query that loads a GoodsReceipt by id alone must also verify it belongs to the caller's
/// Company - the same IDOR risk RfqCompanyGuard/SupplierQuotationCompanyGuard/PurchaseOrderCompanyGuard
/// document and fix, applied here from the start.
/// </summary>
public static class GoodsReceiptCompanyGuard
{
    public static void EnsureBelongsToCompany(this GoodsReceiptEntity receipt, Guid companyId)
    {
        if (receipt.CompanyId != companyId)
        {
            throw new EntityNotFoundException("GoodsReceipt", receipt.Id);
        }
    }
}
