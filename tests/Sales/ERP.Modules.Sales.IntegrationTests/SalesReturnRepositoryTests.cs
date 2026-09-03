using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using SalesReturnAggregate = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;

namespace ERP.Modules.Sales.IntegrationTests;

public class SalesReturnRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new SalesReturnRepository(_factory.Context);

        var salesReturn = SalesReturnAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ret-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15), "Damaged", ActorId);
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, 50m, "Damaged in transit", ActorId);

        repository.Add(salesReturn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(salesReturn.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("RET-1");
        reloaded.Lines.Should().ContainSingle(l => l.LineTotal == 100m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new SalesReturnRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var salesReturn = SalesReturnAggregate.Create(
            Guid.NewGuid(), companyId1, "ret-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15), null, ActorId);
        repository.Add(salesReturn);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "RET-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "RET-1")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAttachedReturn()
    {
        var repository = new SalesReturnRepository(_factory.Context);
        var workflowInstanceId = Guid.NewGuid();

        var salesReturn = SalesReturnAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "ret-wf", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15), null, ActorId);
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 10m, null, ActorId);
        salesReturn.Submit(ActorId);
        salesReturn.AttachWorkflowInstance(workflowInstanceId, ActorId);
        repository.Add(salesReturn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(salesReturn.Id);
    }

    public void Dispose() => _factory.Dispose();
}
