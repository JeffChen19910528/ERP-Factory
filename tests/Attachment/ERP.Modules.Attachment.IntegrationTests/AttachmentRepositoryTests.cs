using ERP.Modules.Attachment.Domain.Attachments;
using ERP.Modules.Attachment.Infrastructure.Persistence;
using ERP.Modules.Attachment.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Attachment.IntegrationTests;

/// <summary>SQLite-backed round-trip: an Attachment's owned Versions collection must survive a save/reload cycle, and repeated concurrent saves must respect the RowVersion concurrency token.</summary>
public class AttachmentRepositoryTests : IDisposable
{
    private readonly AttachmentDbContextFactory _factory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task SaveAndReload_Should_PreserveVersionHistory()
    {
        var repository = new AttachmentRepository(_factory.Context);
        var unitOfWork = new AttachmentUnitOfWork(_factory.Context, Mock.Of<IPublisher>());

        var attachment = AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, "Purchase.Rfq", Guid.NewGuid(),
            "quote.pdf", "Initial quote", "ref/1", "application/pdf", 1024, "hash1", ActorId, DateTimeOffset.UtcNow);
        repository.Add(attachment);
        await unitOfWork.SaveChangesAsync();

        // Clear and reload between each step, mirroring production's one scoped DbContext per request.
        _factory.Context.ChangeTracker.Clear();
        var reloadedForVersion = await repository.GetByIdAsync(attachment.Id);
        reloadedForVersion!.AddVersion("quote-v2.pdf", "ref/2", "application/pdf", 2048, "hash2", ActorId, DateTimeOffset.UtcNow);
        repository.Update(reloadedForVersion);
        await unitOfWork.SaveChangesAsync();

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(attachment.Id);

        reloaded.Should().NotBeNull();
        reloaded!.CurrentVersionNumber.Should().Be(2);
        reloaded.Versions.Should().HaveCount(2);
        reloaded.Versions.Should().Contain(v => v.VersionNumber == 1 && v.ContentHash == "hash1");
        reloaded.Versions.Should().Contain(v => v.VersionNumber == 2 && v.ContentHash == "hash2");
    }

    /// <summary>
    /// Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion, mapped IsRowVersion() on
    /// AttachmentConfiguration) works, mirroring ImportBatchRepositoryTests' own deterministic technique.
    /// </summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var attachment = AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, "Purchase.Rfq", Guid.NewGuid(),
            "quote.pdf", null, "ref/1", "application/pdf", 1024, "hash1", ActorId, DateTimeOffset.UtcNow);
        new AttachmentRepository(_factory.Context).Add(attachment);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new AttachmentRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(attachment.Id);
        tracked.Should().NotBeNull();

        tracked!.Delete(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(AttachmentFile.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    [Theory]
    [InlineData("Purchase.PurchaseRequest")]
    [InlineData("Purchase.Rfq")]
    [InlineData("Purchase.SupplierQuotation")]
    [InlineData("Purchase.PurchaseOrder")]
    [InlineData("Purchase.GoodsReceipt")]
    [InlineData("Purchase.PurchaseReturn")]
    [InlineData("Sales.SalesOrder")]
    [InlineData("MasterData.Customer")]
    [InlineData("MasterData.Supplier")]
    [InlineData("WarehouseManagement.Bin")]
    [InlineData("WarehouseManagement.WarehouseTask")]
    public async Task GetByEntity_Should_ReturnAttachments_ForAnyConsumingModuleEntityType(string entityType)
    {
        var repository = new AttachmentRepository(_factory.Context);
        var unitOfWork = new AttachmentUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
        var entityId = Guid.NewGuid();

        var attachment = AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, entityType, entityId,
            "document.pdf", null, "ref/1", "application/pdf", 1024, "hash1", ActorId, DateTimeOffset.UtcNow);
        repository.Add(attachment);
        await unitOfWork.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var (items, totalCount) = await repository.GetByEntityAsync(TenantId, CompanyId, entityType, entityId, page: 1, pageSize: 20);

        totalCount.Should().Be(1);
        items.Should().ContainSingle(a => a.EntityType == entityType && a.EntityId == entityId);
    }

    [Fact]
    public async Task GetByEntity_Should_ExcludeSoftDeletedAttachments()
    {
        var repository = new AttachmentRepository(_factory.Context);
        var unitOfWork = new AttachmentUnitOfWork(_factory.Context, Mock.Of<IPublisher>());
        var entityId = Guid.NewGuid();

        var attachment = AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, "Purchase.Rfq", entityId,
            "document.pdf", null, "ref/1", "application/pdf", 1024, "hash1", ActorId, DateTimeOffset.UtcNow);
        repository.Add(attachment);
        await unitOfWork.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(attachment.Id);
        reloaded!.Delete(ActorId);
        repository.Update(reloaded);
        await unitOfWork.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var (items, totalCount) = await repository.GetByEntityAsync(TenantId, CompanyId, "Purchase.Rfq", entityId, page: 1, pageSize: 20);

        totalCount.Should().Be(0);
        items.Should().BeEmpty();
    }

    public void Dispose() => _factory.Dispose();
}
