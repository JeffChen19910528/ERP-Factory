namespace ERP.Modules.Organization.Application.Departments.Dtos;

public sealed record DepartmentDto(
    Guid Id,
    Guid CompanyId,
    string Code,
    string Name,
    Guid? ParentDepartmentId,
    Guid? ManagerId,
    string Status);
