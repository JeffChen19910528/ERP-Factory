using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.Modules.Audit.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Audit.IntegrationTests;

public class AuditLogRepositoryTests : IDisposable
{
    private readonly AuditDbContextFactory _factory = new();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAuditLog()
    {
        var repository = new AuditLogRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var auditLog = AuditLog.Record(tenantId, null, actorId, "jane.doe", "Sales", "SalesOrder", "SO-1", "Create", DateTimeOffset.UtcNow);
        repository.Add(auditLog);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(auditLog.Id);

        reloaded.Should().NotBeNull();
        reloaded!.ModuleName.Should().Be("Sales");
        reloaded.Action.Should().Be("Create");
    }

    public void Dispose() => _factory.Dispose();
}
