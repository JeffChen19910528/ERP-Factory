using ERP.Modules.Organization.Application.Departments.Dtos;
using ERP.Modules.Organization.Domain.Departments;

namespace ERP.Modules.Organization.Application.Departments.Mapping;

public static class DepartmentMapping
{
    public static DepartmentDto ToDto(this Department department) => new(
        department.Id,
        department.CompanyId,
        department.Code,
        department.Name,
        department.ParentDepartmentId,
        department.ManagerId,
        department.Status.ToString());
}
