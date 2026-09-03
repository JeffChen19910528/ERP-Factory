using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Mapping;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetRevaluationRunById;

public sealed record GetRevaluationRunByIdQuery(Guid Id) : IQuery<RevaluationRunDto>;

public sealed class GetRevaluationRunByIdQueryHandler(IRevaluationRunRepository runRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetRevaluationRunByIdQuery, RevaluationRunDto>
{
    public async Task<RevaluationRunDto> Handle(GetRevaluationRunByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var run = await runRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("RevaluationRun", request.Id);
        run.EnsureBelongsToCompany(companyId);

        return run.ToDto();
    }
}
