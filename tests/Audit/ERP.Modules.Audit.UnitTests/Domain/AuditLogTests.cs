using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Audit.UnitTests.Domain;

public class AuditLogTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Record_Should_CreateImmutableEntry()
    {
        var occurredAt = DateTimeOffset.UtcNow;

        var auditLog = AuditLog.Record(
            TenantId, Guid.NewGuid(), ActorId, "jane.doe", "Sales", "SalesOrder", "SO-2026-000001", "Create", occurredAt);

        auditLog.ModuleName.Should().Be("Sales");
        auditLog.EntityName.Should().Be("SalesOrder");
        auditLog.Action.Should().Be("Create");
        auditLog.OccurredAt.Should().Be(occurredAt);
        auditLog.DeletedAt.Should().BeNull();
        auditLog.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Record_Should_Throw_When_ModuleNameMissing()
    {
        var act = () => AuditLog.Record(TenantId, null, ActorId, "jane.doe", " ", "SalesOrder", null, "Create", DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "AUDIT_MODULE_REQUIRED");
    }

    [Fact]
    public void Record_Should_Throw_When_EntityNameMissing()
    {
        var act = () => AuditLog.Record(TenantId, null, ActorId, "jane.doe", "Sales", " ", null, "Create", DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "AUDIT_ENTITY_REQUIRED");
    }

    [Fact]
    public void Record_Should_Throw_When_ActionMissing()
    {
        var act = () => AuditLog.Record(TenantId, null, ActorId, "jane.doe", "Sales", "SalesOrder", null, " ", DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "AUDIT_ACTION_REQUIRED");
    }

    [Fact]
    public void Record_Should_AllowNullCompanyId_And_NullEntityId()
    {
        var auditLog = AuditLog.Record(TenantId, null, ActorId, "system", "Identity", "Tenant", null, "Create", DateTimeOffset.UtcNow);

        auditLog.CompanyId.Should().BeNull();
        auditLog.EntityId.Should().BeNull();
    }
}
