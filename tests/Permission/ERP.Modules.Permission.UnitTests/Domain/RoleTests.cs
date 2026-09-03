using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Permission.UnitTests.Domain;

public class RoleTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Role CreateRole(bool isSystemRole = false) =>
        Role.Create(TenantId, "sales-manager", "Sales Manager", "Manages sales team", isSystemRole, ActorId);

    [Fact]
    public void Create_Should_CreateActiveRole()
    {
        var role = CreateRole();

        role.Code.Should().Be("sales-manager");
        role.Status.Should().Be(RoleStatus.Active);
        role.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "RoleCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => Role.Create(TenantId, " ", "Name", null, false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ROLE_CODE_REQUIRED");
    }

    [Fact]
    public void GrantPermission_Should_AddPermission()
    {
        var role = CreateRole();

        role.GrantPermission("Sales.Order.Create", ActorId);

        role.Permissions.Should().ContainSingle(p => p.PermissionCode == "Sales.Order.Create");
    }

    [Fact]
    public void GrantPermission_Should_Throw_When_AlreadyGranted()
    {
        var role = CreateRole();
        role.GrantPermission("Sales.Order.Create", ActorId);

        var act = () => role.GrantPermission("Sales.Order.Create", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERMISSION_ALREADY_GRANTED");
    }

    [Fact]
    public void RevokePermission_Should_RemovePermission()
    {
        var role = CreateRole();
        role.GrantPermission("Sales.Order.Create", ActorId);

        role.RevokePermission("Sales.Order.Create", ActorId);

        role.Permissions.Should().BeEmpty();
    }

    [Fact]
    public void RevokePermission_Should_Throw_When_NotGranted()
    {
        var role = CreateRole();

        var act = () => role.RevokePermission("Sales.Order.Create", ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void Disable_Should_Throw_When_SystemRole()
    {
        var role = CreateRole(isSystemRole: true);

        var act = () => role.Disable(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SYSTEM_ROLE_IMMUTABLE");
    }

    [Fact]
    public void Disable_Then_Enable_Should_RoundTripStatus()
    {
        var role = CreateRole();

        role.Disable(ActorId);
        role.Status.Should().Be(RoleStatus.Disabled);

        role.Enable(ActorId);
        role.Status.Should().Be(RoleStatus.Active);
    }

    [Fact]
    public void Archive_Should_Throw_When_SystemRole()
    {
        var role = CreateRole(isSystemRole: true);

        var act = () => role.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SYSTEM_ROLE_IMMUTABLE");
    }

    [Fact]
    public void Archive_Should_SoftDelete_When_NotSystemRole()
    {
        var role = CreateRole();

        role.Archive(ActorId);

        role.IsDeleted.Should().BeTrue();
        role.Status.Should().Be(RoleStatus.Archived);
    }
}
