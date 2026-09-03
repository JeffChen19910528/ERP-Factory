using ERP.Modules.Finance.Application.PostingRules.Dtos;
using PostingRuleAggregate = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;

namespace ERP.Modules.Finance.Application.PostingRules.Mapping;

public static class PostingRuleMapping
{
    public static PostingRuleDto ToDto(this PostingRuleAggregate rule) =>
        new(rule.Id, rule.EventType, rule.Direction, rule.DebitAccountId, rule.CreditAccountId, rule.IsActive);
}
