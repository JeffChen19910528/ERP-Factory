using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Mapping;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.GetRuleDefinitionById;

public sealed record GetRuleDefinitionByIdQuery(Guid RuleDefinitionId) : IQuery<RuleDefinitionDto>;

public sealed class GetRuleDefinitionByIdQueryHandler(IRuleDefinitionRepository ruleDefinitionRepository)
    : IRequestHandler<GetRuleDefinitionByIdQuery, RuleDefinitionDto>
{
    public async Task<RuleDefinitionDto> Handle(GetRuleDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        return definition.ToDto();
    }
}
