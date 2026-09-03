namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreatePostingRuleRequest(string EventType, string? Direction, Guid DebitAccountId, Guid CreditAccountId);

public sealed record UpdatePostingRuleRequest(Guid DebitAccountId, Guid CreditAccountId);
