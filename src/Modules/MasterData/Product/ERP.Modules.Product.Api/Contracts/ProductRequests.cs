using ProductType = global::ERP.Modules.Product.Domain.Products.ProductType;
using ProductAlternateCodeType = global::ERP.Modules.Product.Domain.Products.ProductAlternateCodeType;

namespace ERP.Modules.Product.Api.Contracts;

public sealed record CreateProductRequest(string Code, string Name, ProductType Type);

public sealed record UpdateProductRequest(string Name, string? Description, Guid? CategoryId, Guid? UnitOfMeasureId);

public sealed record SetProductFlagsRequest(bool IsSaleable, bool IsPurchasable);

public sealed record ChangeStandardCostRequest(decimal NewStandardCost);

public sealed record AddProductAlternateCodeRequest(ProductAlternateCodeType Type, string Value);
