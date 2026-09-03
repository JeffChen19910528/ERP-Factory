using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Mapping;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.GetDepreciationRunById;

public sealed record GetDepreciationRunByIdQuery(Guid Id) : IQuery<DepreciationRunDto>;

public sealed class GetDepreciationRunByIdQueryHandler(IDepreciationRunRepository runRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetDepreciationRunByIdQuery, DepreciationRunDto>
{
    public async Task<DepreciationRunDto> Handle(GetDepreciationRunByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var run = await runRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationRun", request.Id);
        run.EnsureBelongsToCompany(companyId);

        return run.ToDto();
    }
}
