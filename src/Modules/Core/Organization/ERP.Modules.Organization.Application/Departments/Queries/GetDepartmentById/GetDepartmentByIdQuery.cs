using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Application.Departments.Dtos;
using ERP.Modules.Organization.Application.Departments.Mapping;
using ERP.Modules.Organization.Domain.Departments;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentById;

public sealed record GetDepartmentByIdQuery(Guid DepartmentId) : IQuery<DepartmentDto>;

public sealed class GetDepartmentByIdQueryHandler(IDepartmentRepository departmentRepository)
    : IRequestHandler<GetDepartmentByIdQuery, DepartmentDto>
{
    public async Task<DepartmentDto> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
    {
        var department = await departmentRepository.GetByIdAsync(request.DepartmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Department", request.DepartmentId);

        return department.ToDto();
    }
}
