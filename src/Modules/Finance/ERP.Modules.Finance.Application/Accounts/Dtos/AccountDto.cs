namespace ERP.Modules.Finance.Application.Accounts.Dtos;

public sealed record AccountDto(
    Guid Id,
    string AccountCode,
    string AccountName,
    string AccountGroup,
    string AccountCategory,
    string AccountType,
    Guid? ParentAccountId,
    bool IsPostingAllowed,
    Guid? CurrencyId,
    string Status,
    DateOnly EffectiveDate,
    DateTimeOffset? ClosingDate,
    string? Remark);

/// <summary>Computed read (Business Rule 11) - nested DTO rooted at every Account with no parent, or, if a
/// caller supplies a starting AccountId, rooted there instead. No materialized/cached tree state is
/// persisted.</summary>
public sealed record AccountTreeNodeDto(
    Guid Id,
    string AccountCode,
    string AccountName,
    string AccountGroup,
    string AccountCategory,
    string AccountType,
    string Status,
    IReadOnlyList<AccountTreeNodeDto> Children);
