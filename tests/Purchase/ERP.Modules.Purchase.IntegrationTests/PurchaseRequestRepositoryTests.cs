using ERP.Modules.Purchase.Domain.PurchaseRequests;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using PurchaseRequestAggregate = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.IntegrationTests;

public class PurchaseRequestRepositoryTests : IDisposable
{
    private readonly PurchaseDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new PurchaseRequestRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var departmentId = Guid.NewGuid();

        var request = PurchaseRequestAggregate.Create(
            tenantId, companyId, "pr-1", departmentId, ActorId, "Alice", PurchaseRequestPriority.High,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), "CC-1", "BUD-1", "test remark", ActorId);
        request.AddLine(Guid.NewGuid(), "Line note", 5m, Guid.NewGuid(), "line remark", ActorId);

        repository.Add(request);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(request.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("PR-1");
        reloaded.Lines.Should().ContainSingle(l => l.Quantity == 5m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new PurchaseRequestRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var request = PurchaseRequestAggregate.Create(
            Guid.NewGuid(), companyId1, "pr-1", Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        repository.Add(request);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "PR-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "PR-1")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAttachedRequest()
    {
        var repository = new PurchaseRequestRepository(_factory.Context);
        var workflowInstanceId = Guid.NewGuid();

        var request = PurchaseRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "pr-1", Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(Guid.NewGuid(), null, 1m, Guid.NewGuid(), null, ActorId);
        request.Submit(ActorId);
        request.AttachWorkflowInstance(workflowInstanceId, ActorId);
        repository.Add(request);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(request.Id);
    }

    /// <summary>Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion, mapped IsRowVersion() on PurchaseRequestConfiguration) works.</summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var request = PurchaseRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "pr-1", Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        new PurchaseRequestRepository(_factory.Context).Add(request);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new PurchaseRequestRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(request.Id);
        tracked.Should().NotBeNull();

        tracked!.Cancel(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(PurchaseRequestAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
