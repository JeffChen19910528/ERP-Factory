using ERP.SharedKernel.Exceptions;
using RfqEntity = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.Application.Rfqs.Services;

/// <summary>
/// Every command/query that loads an Rfq by id alone must also verify it belongs to the caller's Company -
/// otherwise a user could act on another Company's RFQ simply by knowing its Guid (an IDOR risk flagged
/// during this feature's security review; the same load-by-id-only pattern exists on Purchase Request's own
/// handlers today, an inherited platform gap out of this task's scope to fix, but not one this new feature
/// should repeat). Throws EntityNotFoundException rather than a Forbidden-style error - fail secure by not
/// revealing that a record exists in another Company at all.
/// </summary>
public static class RfqCompanyGuard
{
    public static void EnsureBelongsToCompany(this RfqEntity rfq, Guid companyId)
    {
        if (rfq.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Rfq", rfq.Id);
        }
    }
}
