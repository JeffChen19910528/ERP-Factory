using ERP.Modules.Supplier.Domain.Suppliers;
using ERP.Modules.Supplier.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using SupplierAggregate = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.IntegrationTests;

public class SupplierRepositoryTests : IDisposable
{
    private readonly SupplierDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithAddressesAndContacts()
    {
        var repository = new SupplierRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var supplier = SupplierAggregate.Create(tenantId, companyId, "sup-1", "Acme Supply", SupplierType.Organization, SupplierCategory.Standard, ActorId);
        supplier.AddAddress(SupplierAddressType.Billing, "1 Factory Rd", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);
        supplier.AddContact("Jane Doe", "Sales Manager", "jane@example.com", "12345", isPrimary: true, ActorId);

        repository.Add(supplier);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(supplier.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SUP-1");
        reloaded.Addresses.Should().ContainSingle(a => a.City == "Taipei" && a.IsPrimary);
        reloaded.Contacts.Should().ContainSingle(c => c.Name == "Jane Doe");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new SupplierRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var supplier = SupplierAggregate.Create(Guid.NewGuid(), companyId1, "sup-1", "Acme", SupplierType.Organization, SupplierCategory.Standard, ActorId);
        repository.Add(supplier);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "SUP-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "SUP-1")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedSupplier_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new SupplierRepository(_factory.Context);
        var supplier = SupplierAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "sup-1", "Acme", SupplierType.Organization, SupplierCategory.Standard, ActorId);
        repository.Add(supplier);
        await _factory.Context.SaveChangesAsync();

        supplier.Activate(ActorId);
        supplier.Deactivate(ActorId);
        supplier.Archive(ActorId);
        repository.Update(supplier);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(supplier.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
