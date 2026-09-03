using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.DeactivateRuleDefinition;

public sealed record DeactivateRuleDefinitionCommand(Guid RuleDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "Deactivate";
    public string? EntityId => RuleDefinitionId.ToString();
}

public sealed class DeactivateRuleDefinitionCommandValidator : AbstractValidator<DeactivateRuleDefinitionCommand>
{
    public DeactivateRuleDefinitionCommandValidator() => RuleFor(x => x.RuleDefinitionId).NotEmpty();
}

public sealed class DeactivateRuleDefinitionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateRuleDefinitionCommand>
{
    public async Task Handle(DeactivateRuleDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        definition.Deactivate(currentUser.UserId);
        ruleDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
