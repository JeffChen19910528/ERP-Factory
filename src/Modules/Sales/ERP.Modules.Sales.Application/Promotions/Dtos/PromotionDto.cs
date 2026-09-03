namespace ERP.Modules.Sales.Application.Promotions.Dtos;

public sealed record PromotionDto(
    Guid Id,
    string Code,
    string Name,
    string PromotionType,
    decimal? DiscountValue,
    int? BuyQuantity,
    int? GetQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<Guid> CustomerIds,
    string? CustomerCategory,
    IReadOnlyCollection<Guid> ProductIds,
    string? ProductCategory,
    string Status,
    int Version,
    Guid? PreviousVersionId,
    Guid? RuleDefinitionId,
    DateTimeOffset CreatedAt);
