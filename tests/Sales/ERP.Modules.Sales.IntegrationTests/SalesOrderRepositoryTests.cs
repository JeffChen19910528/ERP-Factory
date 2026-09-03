using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.IntegrationTests;

public class SalesOrderRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new SalesOrderRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var order = SalesOrderAggregate.Create(
            tenantId, companyId, "so-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order.AddLine(Guid.NewGuid(), 5m, 100m, 0m, null, null, null, ActorId);
        order.ConfirmCreated();

        repository.Add(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(order.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SO-1");
        reloaded.Lines.Should().ContainSingle(l => l.LineTotal == 500m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new SalesOrderRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var order = SalesOrderAggregate.Create(
            Guid.NewGuid(), companyId1, "so-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        repository.Add(order);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "SO-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "SO-1")).Should().BeFalse();
    }

    [Fact]
    public async Task ClosedOrder_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new SalesOrderRepository(_factory.Context);
        var order = SalesOrderAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "so-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order.AddLine(Guid.NewGuid(), 1m, 10m, 0m, null, null, null, ActorId);
        order.ConfirmCreated();
        repository.Add(order);
        await _factory.Context.SaveChangesAsync();

        order.Submit(ActorId);
        order.Approve(ActorId);
        order.Close(ActorId);
        repository.Update(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(order.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Recall_Should_Persist_ReturnToDraft()
    {
        var repository = new SalesOrderRepository(_factory.Context);

        var order = SalesOrderAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "so-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order.AddLine(Guid.NewGuid(), 1m, 10m, 0m, null, null, null, ActorId);
        order.ConfirmCreated();
        order.Submit(ActorId);
        repository.Add(order);
        await _factory.Context.SaveChangesAsync();

        order.Recall(ActorId);
        repository.Update(order);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(order.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderStatus.Draft);
    }

    [Fact]
    public async Task CountForYearAsync_Should_IncludeClosedOrders_ButExcludeOtherCompaniesOrYears()
    {
        var repository = new SalesOrderRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var order2026 = SalesOrderAggregate.Create(
            Guid.NewGuid(), companyId, "SO-2026-000001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order2026.AddLine(Guid.NewGuid(), 1m, 10m, 0m, null, null, null, ActorId);
        order2026.ConfirmCreated();
        order2026.Submit(ActorId);
        order2026.Approve(ActorId);
        order2026.Close(ActorId);
        repository.Add(order2026);

        var order2027 = SalesOrderAggregate.Create(
            Guid.NewGuid(), companyId, "SO-2027-000001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 10), null, null, null, null, null, ActorId);
        repository.Add(order2027);

        await _factory.Context.SaveChangesAsync();

        (await repository.CountForYearAsync(companyId, 2026)).Should().Be(1);
        (await repository.CountForYearAsync(companyId, 2027)).Should().Be(1);
        (await repository.CountForYearAsync(Guid.NewGuid(), 2026)).Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();
}
