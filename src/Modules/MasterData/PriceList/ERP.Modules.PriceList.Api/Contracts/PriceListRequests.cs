using PriceListType = global::ERP.Modules.PriceList.Domain.PriceLists.PriceListType;

namespace ERP.Modules.PriceList.Api.Contracts;

public sealed record CreatePriceListRequest(string Code, string Name, PriceListType Type, Guid CurrencyId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);

public sealed record UpdatePriceListRequest(string Name, DateOnly EffectiveFrom, DateOnly? EffectiveTo);

public sealed record AddPriceListItemRequest(Guid ProductId, decimal UnitPrice, decimal MinQuantity);

public sealed record ChangePriceListItemPriceRequest(Guid ProductId, decimal MinQuantity, decimal NewUnitPrice);
