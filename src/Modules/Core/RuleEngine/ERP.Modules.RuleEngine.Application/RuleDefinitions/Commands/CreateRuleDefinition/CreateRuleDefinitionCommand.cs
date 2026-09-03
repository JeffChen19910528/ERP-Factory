using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateRuleDefinition;

public sealed record RuleConditionInput(string Field, RuleOperator Operator, string Value);

public sealed record RuleActionInput(string ActionType, string TargetField, string Value);

public sealed record CreateRuleDefinitionCommand(
    string Code,
    string Name,
    string Category,
    string? Description,
    int Priority,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyCollection<RuleConditionInput> Conditions,
    IReadOnlyCollection<RuleActionInput> Actions) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateRuleDefinitionCommandValidator : AbstractValidator<CreateRuleDefinitionCommand>
{
    public CreateRuleDefinitionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleForEach(x => x.Conditions).ChildRules(condition =>
        {
            condition.RuleFor(c => c.Field).NotEmpty().MaximumLength(100);
            condition.RuleFor(c => c.Operator).IsInEnum();
            condition.RuleFor(c => c.Value).NotNull().MaximumLength(500);
        });
        RuleForEach(x => x.Actions).ChildRules(action =>
        {
            action.RuleFor(a => a.ActionType).NotEmpty().MaximumLength(50);
            action.RuleFor(a => a.TargetField).NotEmpty().MaximumLength(100);
            action.RuleFor(a => a.Value).NotNull().MaximumLength(500);
        });
    }
}

public sealed class CreateRuleDefinitionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateRuleDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateRuleDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = RuleDefinition.Create(
            currentUser.TenantId, request.Code, request.Name, request.Category, request.Description,
            request.Priority, request.EffectiveFrom, request.EffectiveTo, currentUser.UserId);

        foreach (var condition in request.Conditions)
        {
            definition.AddCondition(condition.Field, condition.Operator, condition.Value, currentUser.UserId);
        }

        foreach (var action in request.Actions)
        {
            definition.AddAction(action.ActionType, action.TargetField, action.Value, currentUser.UserId);
        }

        ruleDefinitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}
