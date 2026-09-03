using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Mapping;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Application.Budget.Queries.GetBudgetDefinitionById;

public sealed record GetBudgetDefinitionByIdQuery(Guid Id) : IQuery<BudgetDefinitionDto>;

public sealed class GetBudgetDefinitionByIdQueryHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBudgetDefinitionByIdQuery, BudgetDefinitionDto>
{
    public async Task<BudgetDefinitionDto> Handle(GetBudgetDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.Id);

        definition.EnsureBelongsToCompany(companyId);

        return definition.ToDto();
    }
}
