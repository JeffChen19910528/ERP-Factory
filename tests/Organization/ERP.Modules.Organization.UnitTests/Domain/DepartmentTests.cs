using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Organization.UnitTests.Domain;

public class DepartmentTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Department CreateDepartment(Guid? parentId = null) =>
        Department.Create(TenantId, CompanyId, "SALES", "Sales Department", parentId, ActorId);

    [Fact]
    public void Create_Should_CreateActiveDepartment()
    {
        var department = CreateDepartment();

        department.Status.Should().Be(DepartmentStatus.Active);
        department.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "DepartmentCreated");
    }

    [Fact]
    public void Reparent_Should_Throw_When_SelfReferencing()
    {
        var department = CreateDepartment();

        var act = () => department.Reparent(department.Id, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPARTMENT_CANNOT_BE_OWN_PARENT");
    }

    [Fact]
    public void Reparent_Should_UpdateParent_When_Valid()
    {
        var department = CreateDepartment();
        var newParentId = Guid.NewGuid();

        department.Reparent(newParentId, ActorId);

        department.ParentDepartmentId.Should().Be(newParentId);
    }

    [Fact]
    public void Deactivate_Then_Activate_Should_RoundTripStatus()
    {
        var department = CreateDepartment();

        department.Deactivate(ActorId);
        department.Status.Should().Be(DepartmentStatus.Inactive);

        department.Activate(ActorId);
        department.Status.Should().Be(DepartmentStatus.Active);
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var department = CreateDepartment();

        var act = () => department.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "DEPARTMENT_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_SoftDelete_When_Inactive()
    {
        var department = CreateDepartment();
        department.Deactivate(ActorId);

        department.Archive(ActorId);

        department.IsDeleted.Should().BeTrue();
        department.Status.Should().Be(DepartmentStatus.Archived);
    }
}
