using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using InvoiceRequestAggregate = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;

namespace ERP.Modules.Sales.IntegrationTests;

public class InvoiceRequestRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new InvoiceRequestRepository(_factory.Context);

        var invoiceRequest = InvoiceRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "inv-req-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 2m, 50m, ActorId);

        repository.Add(invoiceRequest);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(invoiceRequest.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("INV-REQ-1");
        reloaded.Lines.Should().ContainSingle(l => l.LineAmount == 100m);
        reloaded.RequestedAmount.Should().Be(100m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new InvoiceRequestRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var invoiceRequest = InvoiceRequestAggregate.Create(
            Guid.NewGuid(), companyId1, "inv-req-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        repository.Add(invoiceRequest);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "INV-REQ-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "INV-REQ-1")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAttachedRequest()
    {
        var repository = new InvoiceRequestRepository(_factory.Context);
        var workflowInstanceId = Guid.NewGuid();

        var invoiceRequest = InvoiceRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "inv-req-wf", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 10m, ActorId);
        invoiceRequest.Submit(ActorId);
        invoiceRequest.AttachWorkflowInstance(workflowInstanceId, ActorId);
        repository.Add(invoiceRequest);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(invoiceRequest.Id);
    }

    [Fact]
    public async Task GetBySalesOrderIdAsync_Should_ReturnAllRequestsForOrder()
    {
        var repository = new InvoiceRequestRepository(_factory.Context);
        var salesOrderId = Guid.NewGuid();

        var first = InvoiceRequestAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "inv-req-a", salesOrderId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        var second = InvoiceRequestAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "inv-req-b", salesOrderId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        var unrelated = InvoiceRequestAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "inv-req-c", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        repository.Add(first);
        repository.Add(second);
        repository.Add(unrelated);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetBySalesOrderIdAsync(salesOrderId);

        results.Should().HaveCount(2);
        results.Select(r => r.Code).Should().BeEquivalentTo(["INV-REQ-A", "INV-REQ-B"]);
    }

    /// <summary>
    /// Concurrency Test - proves the optimistic-concurrency mechanism (RowVersion) itself works: EF
    /// Core includes the concurrency token's original value in the UPDATE's WHERE clause and throws
    /// DbUpdateConcurrencyException when zero rows match, preventing a lost update if two operators
    /// submit/cancel the same invoice request concurrently. SQLite has no auto-generated rowversion
    /// (unlike SQL Server), so the tracked entry's original value is overwritten directly - the same
    /// technique ShipmentRepositoryTests/StockItemRepositoryTests use to exercise this path
    /// deterministically.
    /// </summary>
    [Fact]
    public async Task Submit_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new InvoiceRequestRepository(_factory.Context);
        var invoiceRequest = InvoiceRequestAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "inv-req-rv", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        invoiceRequest.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 10m, ActorId);
        repository.Add(invoiceRequest);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(invoiceRequest.Id);
        tracked!.Submit(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(InvoiceRequestAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
