using ERP.Modules.Product.Domain.Products;
using ERP.Modules.Product.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using ProductAggregate = global::ERP.Modules.Product.Domain.Products.Product;

namespace ERP.Modules.Product.IntegrationTests;

public class ProductRepositoryTests : IDisposable
{
    private readonly ProductDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithAlternateCodes()
    {
        var repository = new ProductRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var product = ProductAggregate.Create(tenantId, companyId, "prod-1", "Widget", ProductType.Inventory, ActorId);
        product.AddAlternateCode(ProductAlternateCodeType.Barcode, "1234567890", ActorId);

        repository.Add(product);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(product.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("PROD-1");
        reloaded.AlternateCodes.Should().ContainSingle(a => a.Value == "1234567890");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new ProductRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var product = ProductAggregate.Create(Guid.NewGuid(), companyId1, "prod-1", "Widget", ProductType.Inventory, ActorId);
        repository.Add(product);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "PROD-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "PROD-1")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedProduct_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new ProductRepository(_factory.Context);
        var product = ProductAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "prod-1", "Widget", ProductType.Inventory, ActorId);
        repository.Add(product);
        await _factory.Context.SaveChangesAsync();

        product.Activate(ActorId);
        product.Discontinue(ActorId);
        product.Archive(ActorId);
        repository.Update(product);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(product.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
