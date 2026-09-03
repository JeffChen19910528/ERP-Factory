using ERP.Modules.Product.Application.Products.Dtos;
using ProductEntity = global::ERP.Modules.Product.Domain.Products.Product;

namespace ERP.Modules.Product.Application.Products.Mapping;

public static class ProductMapping
{
    public static ProductDto ToDto(this ProductEntity product) => new(
        product.Id,
        product.Code,
        product.Name,
        product.Description,
        product.Type.ToString(),
        product.Status.ToString(),
        product.CategoryId,
        product.UnitOfMeasureId,
        product.StandardCost,
        product.IsSaleable,
        product.IsPurchasable,
        product.TrackInventory,
        product.AlternateCodes.Select(a => new ProductAlternateCodeDto(a.Id, a.Type.ToString(), a.Value)).ToArray());
}
