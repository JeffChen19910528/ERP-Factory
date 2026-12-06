using ERP.Modules.Customer.Domain.Customers;
using ERP.Modules.Customer.Infrastructure.Persistence;
using ERP.SharedKernel.Context;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using CustomerAggregate = global::ERP.Modules.Customer.Domain.Customers.Customer;

namespace ERP.Modules.Customer.IntegrationTests;

/// <summary>Regression for the cross-tenant BOLA/IDOR finding: a query filter must hide other tenants' rows
/// from every query on a tenant-scoped DbContext, with no per-handler TenantId predicate required.</summary>
public class TenantIsolationTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private static readonly Guid TenantA = Guid.NewGuid();
    private static readonly Guid TenantB = Guid.NewGuid();

    public TenantIsolationTests() => _connection.Open();

    private CustomerDbContext CreateContext(Guid? authenticatedTenant)
    {
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.IsAuthenticated).Returns(authenticatedTenant.HasValue);
        user.SetupGet(u => u.TenantId).Returns(authenticatedTenant ?? Guid.Empty);

        var context = new CustomerDbContext(
            new DbContextOptionsBuilder<CustomerDbContext>().UseSqlite(_connection).Options, user.Object);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public async Task Query_Should_OnlyReturnRowsOfTheAuthenticatedTenant()
    {
        Guid idOfA;
        using (var seed = CreateContext(null))
        {
            var a = CustomerAggregate.Create(TenantA, Guid.NewGuid(), "a-1", "Tenant A", CustomerType.Organization, CustomerCategory.Standard, Guid.NewGuid());
            var b = CustomerAggregate.Create(TenantB, Guid.NewGuid(), "b-1", "Tenant B", CustomerType.Organization, CustomerCategory.Standard, Guid.NewGuid());
            seed.Customers.AddRange(a, b);
            await seed.SaveChangesAsync();
            idOfA = a.Id;
        }

        using var asB = CreateContext(TenantB);
        (await asB.Customers.AnyAsync(c => c.Id == idOfA)).Should().BeFalse("tenant B must not see tenant A's customer by id");
        (await asB.Customers.ToListAsync()).Should().ContainSingle().Which.TenantId.Should().Be(TenantB);

        using var asA = CreateContext(TenantA);
        (await asA.Customers.AnyAsync(c => c.Id == idOfA)).Should().BeTrue();

        using var system = CreateContext(null);
        (await system.Customers.CountAsync()).Should().Be(2, "no tenant context (system/anonymous) is unfiltered");
    }

    public void Dispose() => _connection.Dispose();
}
