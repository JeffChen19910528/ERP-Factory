using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Departments.Events;

public sealed record DepartmentCreated(Guid DepartmentId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record DepartmentUpdated(Guid DepartmentId) : DomainEvent;

public sealed record DepartmentDeactivated(Guid DepartmentId) : DomainEvent;

public sealed record DepartmentActivated(Guid DepartmentId) : DomainEvent;

public sealed record DepartmentArchived(Guid DepartmentId) : DomainEvent;
