using ERP.SharedKernel.Domain;

namespace ERP.Modules.Product.Domain.Products;

/// <summary>Child entity - a Product may have multiple alternate identifiers (barcodes, supplier SKUs, aliases).</summary>
public sealed class ProductAlternateCode : Entity<Guid>
{
    public Guid ProductId { get; private set; }

    public ProductAlternateCodeType Type { get; private set; }

    public string Value { get; private set; } = null!;

    private ProductAlternateCode()
    {
    }

    internal ProductAlternateCode(Guid productId, ProductAlternateCodeType type, string value)
        : base(Guid.NewGuid())
    {
        ProductId = productId;
        Type = type;
        Value = value;
    }
}
