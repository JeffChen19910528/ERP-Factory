using ERP.Modules.Customer.Domain.Customers;
using ERP.Modules.Customer.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using CustomerAggregate = global::ERP.Modules.Customer.Domain.Customers.Customer;

namespace ERP.Modules.Customer.IntegrationTests;

public class CustomerRepositoryTests : IDisposable
{
    private readonly CustomerDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithAddressesAndContacts()
    {
        var repository = new CustomerRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var customer = CustomerAggregate.Create(tenantId, companyId, "cust-1", "Acme Trading", CustomerType.Organization, CustomerCategory.Standard, ActorId);
        customer.AddAddress(CustomerAddressType.Billing, "123 Main St", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);
        customer.AddContact("John Doe", "Manager", "john@example.com", "12345", isPrimary: true, ActorId);

        repository.Add(customer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(customer.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("CUST-1");
        reloaded.Addresses.Should().ContainSingle(a => a.City == "Taipei" && a.IsPrimary);
        reloaded.Contacts.Should().ContainSingle(c => c.Name == "John Doe" && c.Email!.Value == "john@example.com");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new CustomerRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var customer = CustomerAggregate.Create(Guid.NewGuid(), companyId1, "cust-1", "Acme", CustomerType.Organization, CustomerCategory.Standard, ActorId);
        repository.Add(customer);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "CUST-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "CUST-1")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedCustomer_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new CustomerRepository(_factory.Context);
        var customer = CustomerAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "cust-1", "Acme", CustomerType.Organization, CustomerCategory.Standard, ActorId);
        repository.Add(customer);
        await _factory.Context.SaveChangesAsync();

        customer.Activate(ActorId);
        customer.Deactivate(ActorId);
        customer.Archive(ActorId);
        repository.Update(customer);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(customer.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
