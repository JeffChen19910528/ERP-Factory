using ERP.Modules.Product.Domain.Products;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using ProductAggregate = global::ERP.Modules.Product.Domain.Products.Product;

namespace ERP.Modules.Product.UnitTests.Domain;

public class ProductTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ProductAggregate CreateProduct(ProductType type = ProductType.Inventory) =>
        ProductAggregate.Create(TenantId, CompanyId, "prod-001", "Widget", type, ActorId);

    [Fact]
    public void Create_Should_CreateDraftProduct_With_DefaultFlags()
    {
        var product = CreateProduct();

        product.Code.Should().Be("PROD-001");
        product.Status.Should().Be(ProductStatus.Draft);
        product.IsSaleable.Should().BeTrue();
        product.IsPurchasable.Should().BeTrue();
        product.TrackInventory.Should().BeTrue();
        product.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "ProductCreated");
    }

    [Fact]
    public void Create_Should_SetDefaults_ForDigitalProduct()
    {
        var product = CreateProduct(ProductType.Digital);

        product.IsPurchasable.Should().BeFalse();
        product.TrackInventory.Should().BeFalse();
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => ProductAggregate.Create(TenantId, CompanyId, " ", "Widget", ProductType.Inventory, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PRODUCT_CODE_REQUIRED");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var product = CreateProduct();

        product.Activate(ActorId);
        product.Status.Should().Be(ProductStatus.Active);
        product.CanBeSold().Should().BeTrue();

        product.Discontinue(ActorId);
        product.Status.Should().Be(ProductStatus.Discontinued);
        product.CanBeSold().Should().BeFalse();

        product.Archive(ActorId);
        product.Status.Should().Be(ProductStatus.Archived);
        product.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Archive_Should_Throw_When_NotDiscontinued()
    {
        var product = CreateProduct();

        var act = () => product.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PRODUCT_INVALID_TRANSITION");
    }

    [Fact]
    public void ChangeStandardCost_Should_Throw_When_Negative()
    {
        var product = CreateProduct();

        var act = () => product.ChangeStandardCost(-1, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PRODUCT_STANDARD_COST_INVALID");
    }

    [Fact]
    public void SetSaleable_Should_AffectCanBeSold()
    {
        var product = CreateProduct();
        product.Activate(ActorId);

        product.SetSaleable(false, ActorId);

        product.CanBeSold().Should().BeFalse();
    }

    [Fact]
    public void AddAlternateCode_Should_Throw_When_Duplicate()
    {
        var product = CreateProduct();
        product.AddAlternateCode(ProductAlternateCodeType.Barcode, "1234567890", ActorId);

        var act = () => product.AddAlternateCode(ProductAlternateCodeType.Barcode, "1234567890", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PRODUCT_ALTERNATE_CODE_DUPLICATE");
    }

    [Fact]
    public void AddAlternateCode_Should_AddCode()
    {
        var product = CreateProduct();

        product.AddAlternateCode(ProductAlternateCodeType.Barcode, "1234567890", ActorId);

        product.AlternateCodes.Should().ContainSingle(c => c.Value == "1234567890");
    }
}
