using ERP.SharedKernel.Exceptions;
using PostingRuleAggregate = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;

namespace ERP.Modules.Finance.Application.PostingRules.Services;

public static class PostingRuleCompanyGuard
{
    public static void EnsureBelongsToCompany(this PostingRuleAggregate postingRule, Guid companyId)
    {
        if (postingRule.CompanyId != companyId)
        {
            throw new EntityNotFoundException("PostingRule", postingRule.Id);
        }
    }
}
