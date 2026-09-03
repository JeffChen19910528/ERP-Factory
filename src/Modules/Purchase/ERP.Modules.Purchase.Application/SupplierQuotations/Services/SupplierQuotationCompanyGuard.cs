using ERP.SharedKernel.Exceptions;
using SupplierQuotationEntity = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Services;

/// <summary>
/// Every command/query that loads a SupplierQuotation by id alone must also verify it belongs to the
/// caller's Company - the same IDOR risk RfqCompanyGuard documents and fixes for Rfq, applied here from the
/// start rather than found afterward. Throws EntityNotFoundException rather than a Forbidden-style error -
/// fail secure by not revealing that a record exists in another Company at all.
/// </summary>
public static class SupplierQuotationCompanyGuard
{
    public static void EnsureBelongsToCompany(this SupplierQuotationEntity quotation, Guid companyId)
    {
        if (quotation.CompanyId != companyId)
        {
            throw new EntityNotFoundException("SupplierQuotation", quotation.Id);
        }
    }
}
