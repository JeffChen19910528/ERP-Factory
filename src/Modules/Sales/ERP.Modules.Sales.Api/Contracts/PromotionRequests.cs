using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreatePromotionRequest(
    string Code,
    string Name,
    PromotionType PromotionType,
    decimal? DiscountValue,
    int? BuyQuantity,
    int? GetQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<Guid>? CustomerIds,
    string? CustomerCategory,
    IReadOnlyCollection<Guid>? ProductIds,
    string? ProductCategory);

public sealed record UpdatePromotionRequest(
    string Name,
    PromotionType PromotionType,
    decimal? DiscountValue,
    int? BuyQuantity,
    int? GetQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<Guid>? CustomerIds,
    string? CustomerCategory,
    IReadOnlyCollection<Guid>? ProductIds,
    string? ProductCategory);
