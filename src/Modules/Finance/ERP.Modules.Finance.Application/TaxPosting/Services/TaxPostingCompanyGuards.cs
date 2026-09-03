using ERP.SharedKernel.Exceptions;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxSettlementAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Application.TaxPosting.Services;

/// <summary>Mirrors RevaluationRunCompanyGuard exactly (Risk - a caller in Company B must never even learn a
/// Company A row exists, so a mismatch is surfaced as a 404, never a 403 - no IDOR).</summary>
public static class TaxPostingCompanyGuards
{
    public static void EnsureBelongsToCompany(this TaxAccountMappingAggregate mapping, Guid companyId)
    {
        if (mapping.CompanyId != companyId)
        {
            throw new EntityNotFoundException("TaxAccountMapping", mapping.Id);
        }
    }

    public static void EnsureBelongsToCompany(this TaxPostingAggregate posting, Guid companyId)
    {
        if (posting.CompanyId != companyId)
        {
            throw new EntityNotFoundException("TaxPosting", posting.Id);
        }
    }

    public static void EnsureBelongsToCompany(this TaxSettlementAggregate settlement, Guid companyId)
    {
        if (settlement.CompanyId != companyId)
        {
            throw new EntityNotFoundException("TaxSettlement", settlement.Id);
        }
    }
}
