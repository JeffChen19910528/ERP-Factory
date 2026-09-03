using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.ImportExport.Infrastructure.Persistence;
using ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.ImportExport.IntegrationTests;

/// <summary>SQLite-backed round-trip: an ImportBatch's owned Rows collection (the rollback ledger) must survive a save/reload cycle, and repeated concurrent saves must respect the RowVersion concurrency token.</summary>
public class ImportBatchRepositoryTests : IDisposable
{
    private readonly ImportExportDbContextFactory _factory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task SaveAndReload_Should_PreserveRowLedger()
    {
        var repository = new ImportBatchRepository(_factory.Context);
        var unitOfWork = new ImportExportUnitOfWork(_factory.Context, Mock.Of<IPublisher>());

        var batch = ImportBatch.Upload(Guid.NewGuid(), TenantId, "Core.RolePermissionAssignment", "ref/upload.csv", "roles.csv", ImportFileFormat.Csv, ActorId, "Alice", DateTimeOffset.UtcNow);
        repository.Add(batch);
        await unitOfWork.SaveChangesAsync();

        // Clear and reload between each step, exactly as production does with one scoped DbContext per
        // request - reusing one tracked instance across sequential saves without reloading would give the
        // RowVersion concurrency token a stale in-memory "original value" to compare against.
        _factory.Context.ChangeTracker.Clear();
        var reloadedForValidation = await repository.GetByIdAsync(batch.Id);
        reloadedForValidation!.MarkValidated(2, 2, 0, "{}", DateTimeOffset.UtcNow);
        repository.Update(reloadedForValidation);
        await unitOfWork.SaveChangesAsync();

        _factory.Context.ChangeTracker.Clear();
        var reloadedForCommit = await repository.GetByIdAsync(batch.Id);
        reloadedForCommit!.Commit(
        [
            (1, ImportRowOperation.Created, "role1:perm1", null),
            (2, ImportRowOperation.Created, "role1:perm2", null)
        ], isAsync: false, DateTimeOffset.UtcNow);
        repository.Update(reloadedForCommit);
        await unitOfWork.SaveChangesAsync();

        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(batch.Id);
        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(ImportBatchStatus.Committed);
        reloaded.Rows.Should().HaveCount(2);
        reloaded.Rows.Should().Contain(r => r.EntityId == "role1:perm1" && r.Operation == ImportRowOperation.Created);
    }

    /// <summary>
    /// Proves the optimistic-concurrency mechanism (AggregateRoot.RowVersion, mapped IsRowVersion() on
    /// ImportBatchConfiguration) works: EF Core includes the concurrency token's *original* value in the
    /// UPDATE's WHERE clause and throws DbUpdateConcurrencyException when zero rows match. SQLite (used
    /// here) has no rowversion auto-generation like SQL Server, so the tracked entry's original value is
    /// overwritten directly - the same deterministic technique Dashboard's own repository concurrency test uses.
    /// </summary>
    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var batch = ImportBatch.Upload(Guid.NewGuid(), TenantId, "Core.RolePermissionAssignment", "ref/upload.csv", "roles.csv", ImportFileFormat.Csv, ActorId, "Alice", DateTimeOffset.UtcNow);
        new ImportBatchRepository(_factory.Context).Add(batch);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new ImportBatchRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(batch.Id);
        tracked.Should().NotBeNull();

        tracked!.MarkValidated(1, 1, 0, "{}", DateTimeOffset.UtcNow);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(ImportBatch.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
