using ERP.SharedKernel.Exceptions;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Services;

/// <summary>Mirrors DepreciationRunCompanyGuard exactly (Risk 7 - a caller in Company B must never even learn
/// a Company A Run exists, so a mismatch is surfaced as a 404, never a 403).</summary>
public static class RevaluationRunCompanyGuard
{
    public static void EnsureBelongsToCompany(this RevaluationRunAggregate run, Guid companyId)
    {
        if (run.CompanyId != companyId)
        {
            throw new EntityNotFoundException("RevaluationRun", run.Id);
        }
    }
}
