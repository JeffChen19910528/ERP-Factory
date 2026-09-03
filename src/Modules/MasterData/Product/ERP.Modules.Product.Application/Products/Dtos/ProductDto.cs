namespace ERP.Modules.Product.Application.Products.Dtos;

public sealed record ProductAlternateCodeDto(Guid Id, string Type, string Value);

public sealed record ProductDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string Type,
    string Status,
    Guid? CategoryId,
    Guid? UnitOfMeasureId,
    decimal StandardCost,
    bool IsSaleable,
    bool IsPurchasable,
    bool TrackInventory,
    IReadOnlyCollection<ProductAlternateCodeDto> AlternateCodes);
