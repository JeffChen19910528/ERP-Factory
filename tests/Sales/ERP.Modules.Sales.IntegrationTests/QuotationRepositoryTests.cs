using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using QuotationAggregate = global::ERP.Modules.Sales.Domain.Quotations.Quotation;

namespace ERP.Modules.Sales.IntegrationTests;

public class QuotationRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithLines()
    {
        var repository = new QuotationRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var quotation = QuotationAggregate.Create(
            tenantId, companyId, "quo-1", customerId, Guid.NewGuid(), Guid.NewGuid(), 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), null, null, "test remark", ActorId);
        quotation.AddLine(Guid.NewGuid(), 5m, 100m, 10m, null, "line remark", ActorId);

        repository.Add(quotation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(quotation.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("QUO-1");
        reloaded.Lines.Should().ContainSingle(l => l.LineTotal == 450m);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new QuotationRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var quotation = QuotationAggregate.Create(
            Guid.NewGuid(), companyId1, "quo-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), null, null, null, ActorId);
        repository.Add(quotation);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "QUO-1")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "QUO-1")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAttachedQuotation()
    {
        var repository = new QuotationRepository(_factory.Context);
        var workflowInstanceId = Guid.NewGuid();

        var quotation = QuotationAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "quo-1", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), null, null, null, ActorId);
        quotation.AddLine(Guid.NewGuid(), 1m, 100m, 0m, null, null, ActorId);
        quotation.Submit(ActorId);
        quotation.AttachWorkflowInstance(workflowInstanceId, ActorId);
        repository.Add(quotation);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(quotation.Id);
    }

    public void Dispose() => _factory.Dispose();
}
