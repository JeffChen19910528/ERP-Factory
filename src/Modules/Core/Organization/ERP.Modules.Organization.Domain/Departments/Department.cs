using ERP.Modules.Organization.Domain.Departments.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Organization.Domain.Departments;

/// <summary>
/// Aggregate Root. Owned by a single Company; supports an unlimited-depth hierarchy via
/// ParentDepartmentId. No dedicated specification file exists yet (same gap as Tenant/Role) -
/// modeled at the shape MODULES.md / Company.md (Referenced By: Department) require.
/// ManagerId references an Employee, which is out of Phase 1 scope - stored as a plain Guid,
/// not validated against an Employee aggregate until Master Data (Phase 2) exists.
/// </summary>
public sealed class Department : CompanyOwnedAggregateRoot<Guid>
{
    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public Guid? ParentDepartmentId { get; private set; }

    public Guid? ManagerId { get; private set; }

    public DepartmentStatus Status { get; private set; }

    private Department()
    {
    }

    private Department(Guid id, Guid tenantId, Guid companyId, string code, string name, Guid? parentDepartmentId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        ParentDepartmentId = parentDepartmentId;
        Status = DepartmentStatus.Active;
        MarkCreated(createdBy);
    }

    public static Department Create(
        Guid tenantId, Guid companyId, string code, string name, Guid? parentDepartmentId, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("DEPARTMENT_CODE_REQUIRED", "Department code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DEPARTMENT_NAME_REQUIRED", "Department name is required.");
        }

        var department = new Department(Guid.NewGuid(), tenantId, companyId, code.Trim(), name.Trim(), parentDepartmentId, createdBy);
        department.RaiseDomainEvent(new DepartmentCreated(department.Id, department.CompanyId, department.Code, department.Name));
        return department;
    }

    public void Update(string name, Guid? managerId, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DEPARTMENT_NAME_REQUIRED", "Department name is required.");
        }

        Name = name.Trim();
        ManagerId = managerId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepartmentUpdated(Id));
    }

    public void Reparent(Guid? newParentDepartmentId, Guid actorId)
    {
        if (newParentDepartmentId == Id)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_CANNOT_BE_OWN_PARENT", "A department cannot be its own parent.");
        }

        ParentDepartmentId = newParentDepartmentId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepartmentUpdated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != DepartmentStatus.Active)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_INVALID_TRANSITION", "Only an Active department can be deactivated.");
        }

        Status = DepartmentStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepartmentDeactivated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status != DepartmentStatus.Inactive)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_INVALID_TRANSITION", "Only an Inactive department can be activated.");
        }

        Status = DepartmentStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new DepartmentActivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != DepartmentStatus.Inactive)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_INVALID_TRANSITION", "Only an Inactive department can be archived.");
        }

        Status = DepartmentStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new DepartmentArchived(Id));
    }
}
