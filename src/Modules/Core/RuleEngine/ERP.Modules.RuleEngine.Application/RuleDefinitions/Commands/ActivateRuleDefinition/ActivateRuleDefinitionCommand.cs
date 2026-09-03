using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.ActivateRuleDefinition;

public sealed record ActivateRuleDefinitionCommand(Guid RuleDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "Activate";
    public string? EntityId => RuleDefinitionId.ToString();
}

public sealed class ActivateRuleDefinitionCommandValidator : AbstractValidator<ActivateRuleDefinitionCommand>
{
    public ActivateRuleDefinitionCommandValidator() => RuleFor(x => x.RuleDefinitionId).NotEmpty();
}

/// <summary>
/// Enforces "at most one Active version per Code" (check-then-create within one unit of work,
/// same pattern as Warehouse's "one default warehouse per company" invariant): if another version
/// of the same Code is currently Active, it is deactivated first, in the same transaction.
/// </summary>
public sealed class ActivateRuleDefinitionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateRuleDefinitionCommand>
{
    public async Task Handle(ActivateRuleDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        var currentActive = await ruleDefinitionRepository.GetActiveByCodeAsync(definition.TenantId, definition.Code, cancellationToken);
        if (currentActive is not null && currentActive.Id != definition.Id)
        {
            currentActive.Deactivate(currentUser.UserId);
            ruleDefinitionRepository.Update(currentActive);
        }

        definition.Activate(currentUser.UserId);
        ruleDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
