using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateRuleDefinition;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.UpdateRuleDefinition;

/// <summary>Draft-only edit: name/description/priority/effective dates and the full conditions/actions set (replaced wholesale).</summary>
public sealed record UpdateRuleDefinitionCommand(
    Guid RuleDefinitionId,
    string Name,
    string Category,
    string? Description,
    int Priority,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyCollection<RuleConditionInput> Conditions,
    IReadOnlyCollection<RuleActionInput> Actions) : ICommand, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "Update";
    public string? EntityId => RuleDefinitionId.ToString();
}

public sealed class UpdateRuleDefinitionCommandValidator : AbstractValidator<UpdateRuleDefinitionCommand>
{
    public UpdateRuleDefinitionCommandValidator()
    {
        RuleFor(x => x.RuleDefinitionId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
    }
}

public sealed class UpdateRuleDefinitionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateRuleDefinitionCommand>
{
    public async Task Handle(UpdateRuleDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        definition.Update(request.Name, request.Category, request.Description, request.Priority, request.EffectiveFrom, request.EffectiveTo, currentUser.UserId);
        definition.ReplaceConditions(request.Conditions.Select(c => (c.Field, c.Operator, c.Value)), currentUser.UserId);
        definition.ReplaceActions(request.Actions.Select(a => (a.ActionType, a.TargetField, a.Value)), currentUser.UserId);

        ruleDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
