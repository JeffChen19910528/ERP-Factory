namespace ERP.Modules.Finance.Application.PostingRules.Dtos;

public sealed record PostingRuleDto(
    Guid Id, string EventType, string? Direction, Guid DebitAccountId, Guid CreditAccountId, bool IsActive);
