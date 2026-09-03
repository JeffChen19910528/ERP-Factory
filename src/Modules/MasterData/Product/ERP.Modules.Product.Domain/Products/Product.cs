using ERP.Modules.Product.Domain.Products.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Product.Domain.Products;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture (see Customer/README.md).
/// CategoryId and UnitOfMeasureId are opaque Guids - Product Category / Unit are listed in
/// MODULES.md's Master Data group but were not part of the 7 modules requested for this phase, so
/// they are not validated here (same deferred-cross-module-validation pattern as Customer's
/// PreferredCurrencyId).
/// </summary>
public sealed class Product : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<ProductAlternateCode> _alternateCodes = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public ProductType Type { get; private set; }

    public ProductStatus Status { get; private set; }

    public Guid? CategoryId { get; private set; }

    public Guid? UnitOfMeasureId { get; private set; }

    public decimal StandardCost { get; private set; }

    /// <summary>Independent capability flags, not a state machine (database-standard.md's "never use multiple Boolean flags" targets substituting for Status - these are orthogonal capabilities that can combine freely).</summary>
    public bool IsSaleable { get; private set; }

    public bool IsPurchasable { get; private set; }

    public bool TrackInventory { get; private set; }

    public IReadOnlyCollection<ProductAlternateCode> AlternateCodes => _alternateCodes.AsReadOnly();

    private Product()
    {
    }

    private Product(Guid id, Guid tenantId, Guid companyId, string code, string name, ProductType type, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        Status = ProductStatus.Draft;
        StandardCost = 0m;
        IsSaleable = true;
        IsPurchasable = type != ProductType.Digital;
        TrackInventory = type == ProductType.Inventory;
        MarkCreated(createdBy);
    }

    public static Product Create(Guid tenantId, Guid companyId, string code, string name, ProductType type, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PRODUCT_CODE_REQUIRED", "Product code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("PRODUCT_NAME_REQUIRED", "Product name is required.");
        }

        var product = new Product(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, createdBy);
        product.RaiseDomainEvent(new ProductCreated(product.Id, product.TenantId, product.CompanyId, product.Code, product.Name));
        return product;
    }

    public void Update(string name, string? description, Guid? categoryId, Guid? unitOfMeasureId, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("PRODUCT_NAME_REQUIRED", "Product name is required.");
        }

        Name = name.Trim();
        Description = description?.Trim();
        CategoryId = categoryId;
        UnitOfMeasureId = unitOfMeasureId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ProductUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (ProductStatus.Draft or ProductStatus.Discontinued))
        {
            throw new BusinessRuleViolationException("PRODUCT_INVALID_TRANSITION", "Only a Draft or Discontinued product can become Active.");
        }

        Status = ProductStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ProductActivated(Id));
    }

    public void Discontinue(Guid actorId)
    {
        if (Status != ProductStatus.Active)
        {
            throw new BusinessRuleViolationException("PRODUCT_INVALID_TRANSITION", "Only an Active product can be discontinued.");
        }

        Status = ProductStatus.Discontinued;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ProductDiscontinued(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != ProductStatus.Discontinued)
        {
            throw new BusinessRuleViolationException("PRODUCT_INVALID_TRANSITION", "Only a Discontinued product can be archived.");
        }

        Status = ProductStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new ProductArchived(Id));
    }

    /// <summary>"Product must be Saleable" (sales-order.metadata.md) - Sales checks this before allowing a line.</summary>
    public bool CanBeSold() => Status == ProductStatus.Active && IsSaleable;

    public bool CanBePurchased() => Status == ProductStatus.Active && IsPurchasable;

    public void SetSaleable(bool isSaleable, Guid actorId)
    {
        IsSaleable = isSaleable;
        MarkUpdated(actorId);
    }

    public void SetPurchasable(bool isPurchasable, Guid actorId)
    {
        IsPurchasable = isPurchasable;
        MarkUpdated(actorId);
    }

    public void ChangeStandardCost(decimal newStandardCost, Guid actorId)
    {
        if (newStandardCost < 0)
        {
            throw new DomainException("PRODUCT_STANDARD_COST_INVALID", "Standard cost cannot be negative.");
        }

        StandardCost = newStandardCost;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ProductStandardCostChanged(Id, newStandardCost));
    }

    public void AddAlternateCode(ProductAlternateCodeType type, string value, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("PRODUCT_ALTERNATE_CODE_REQUIRED", "Alternate code value is required.");
        }

        if (_alternateCodes.Any(a => a.Type == type && a.Value == value))
        {
            throw new BusinessRuleViolationException("PRODUCT_ALTERNATE_CODE_DUPLICATE", "This alternate code already exists for the product.");
        }

        _alternateCodes.Add(new ProductAlternateCode(Id, type, value.Trim()));
        MarkUpdated(actorId);
    }
}
