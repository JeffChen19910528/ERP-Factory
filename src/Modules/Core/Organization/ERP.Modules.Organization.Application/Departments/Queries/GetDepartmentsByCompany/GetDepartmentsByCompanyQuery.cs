using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Application.Departments.Dtos;
using MediatR;

namespace ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentsByCompany;

public sealed record GetDepartmentsByCompanyQuery(Guid CompanyId) : IQuery<IReadOnlyCollection<DepartmentDto>>;

public interface IDepartmentReadStore
{
    Task<IReadOnlyCollection<DepartmentDto>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public sealed class GetDepartmentsByCompanyQueryHandler(IDepartmentReadStore readStore)
    : IRequestHandler<GetDepartmentsByCompanyQuery, IReadOnlyCollection<DepartmentDto>>
{
    public Task<IReadOnlyCollection<DepartmentDto>> Handle(GetDepartmentsByCompanyQuery request, CancellationToken cancellationToken) =>
        readStore.GetByCompanyAsync(request.CompanyId, cancellationToken);
}
