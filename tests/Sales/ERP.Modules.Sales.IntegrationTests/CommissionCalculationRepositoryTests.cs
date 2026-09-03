using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CommissionCalculationAggregate = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;

namespace ERP.Modules.Sales.IntegrationTests;

public class CommissionCalculationRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CommissionCalculationAggregate Create(Guid tenantId, Guid companyId, Guid? salesOrderId = null) =>
        CommissionCalculationAggregate.Create(
            tenantId, companyId, salesOrderId ?? Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 15000m, 350m, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new CommissionCalculationRepository(_factory.Context);
        var calculation = Create(Guid.NewGuid(), Guid.NewGuid());

        repository.Add(calculation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(calculation.Id);

        reloaded.Should().NotBeNull();
        reloaded!.ComputedAmount.Should().Be(350m);
        reloaded.OrderTotal.Should().Be(15000m);
    }

    [Fact]
    public async Task GetBySalesOrderIdAsync_Should_ReturnTheMatchingCalculation()
    {
        var repository = new CommissionCalculationRepository(_factory.Context);
        var salesOrderId = Guid.NewGuid();
        var calculation = Create(Guid.NewGuid(), Guid.NewGuid(), salesOrderId);

        repository.Add(calculation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetBySalesOrderIdAsync(salesOrderId);

        reloaded.Should().NotBeNull();
        reloaded!.Id.Should().Be(calculation.Id);
    }

    [Fact]
    public async Task GetBySalesOrderIdAsync_Should_ReturnNull_When_NoneExists()
    {
        var repository = new CommissionCalculationRepository(_factory.Context);

        var reloaded = await repository.GetBySalesOrderIdAsync(Guid.NewGuid());

        reloaded.Should().BeNull();
    }

    [Fact]
    public async Task Update_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new CommissionCalculationRepository(_factory.Context);
        var calculation = Create(Guid.NewGuid(), Guid.NewGuid());
        repository.Add(calculation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(calculation.Id);
        tracked!.Approve(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(CommissionCalculationAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
