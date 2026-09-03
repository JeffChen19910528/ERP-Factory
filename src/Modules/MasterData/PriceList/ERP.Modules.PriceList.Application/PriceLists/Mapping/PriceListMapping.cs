using ERP.Modules.PriceList.Application.PriceLists.Dtos;
using PriceListEntity = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;

namespace ERP.Modules.PriceList.Application.PriceLists.Mapping;

public static class PriceListMapping
{
    public static PriceListDto ToDto(this PriceListEntity priceList) => new(
        priceList.Id,
        priceList.Code,
        priceList.Name,
        priceList.Type.ToString(),
        priceList.CurrencyId,
        priceList.Status.ToString(),
        priceList.EffectiveFrom,
        priceList.EffectiveTo,
        priceList.Items.Select(i => new PriceListItemDto(i.Id, i.ProductId, i.UnitPrice, i.MinQuantity)).ToArray());
}
