using ERP.Modules.Sales.Application.Promotions.Dtos;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;

namespace ERP.Modules.Sales.Application.Promotions.Mapping;

public static class PromotionMapping
{
    public static PromotionDto ToDto(this PromotionAggregate promotion) =>
        new(
            promotion.Id,
            promotion.Code,
            promotion.Name,
            promotion.PromotionType.ToString(),
            promotion.DiscountValue,
            promotion.BuyQuantity,
            promotion.GetQuantity,
            promotion.EffectiveFrom,
            promotion.EffectiveTo,
            promotion.Priority,
            promotion.CustomerIds,
            promotion.CustomerCategory,
            promotion.ProductIds,
            promotion.ProductCategory,
            promotion.Status.ToString(),
            promotion.Version,
            promotion.PreviousVersionId,
            promotion.RuleDefinitionId,
            promotion.CreatedAt);
}
