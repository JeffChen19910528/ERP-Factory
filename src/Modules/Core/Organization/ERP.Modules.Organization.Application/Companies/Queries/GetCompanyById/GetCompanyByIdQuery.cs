using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Application.Companies.Dtos;
using ERP.Modules.Organization.Application.Companies.Mapping;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Queries.GetCompanyById;

public sealed record GetCompanyByIdQuery(Guid CompanyId) : IQuery<CompanyDto>;

public sealed class GetCompanyByIdQueryHandler(ICompanyRepository companyRepository)
    : IRequestHandler<GetCompanyByIdQuery, CompanyDto>
{
    public async Task<CompanyDto> Handle(GetCompanyByIdQuery request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        return company.ToDto();
    }
}
