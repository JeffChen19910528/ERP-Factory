namespace ERP.Modules.PriceList.Application.PriceLists.Dtos;

public sealed record PriceListItemDto(Guid Id, Guid ProductId, decimal UnitPrice, decimal MinQuantity);

public sealed record PriceListDto(
    Guid Id,
    string Code,
    string Name,
    string Type,
    Guid CurrencyId,
    string Status,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyCollection<PriceListItemDto> Items);
