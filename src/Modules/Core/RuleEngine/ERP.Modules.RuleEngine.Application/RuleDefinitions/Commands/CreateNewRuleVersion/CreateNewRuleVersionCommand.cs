using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.CreateNewRuleVersion;

public sealed record CreateNewRuleVersionCommand(Guid RuleDefinitionId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "CreateNewVersion";
    public string? EntityId => RuleDefinitionId.ToString();
}

public sealed class CreateNewRuleVersionCommandValidator : AbstractValidator<CreateNewRuleVersionCommand>
{
    public CreateNewRuleVersionCommandValidator() => RuleFor(x => x.RuleDefinitionId).NotEmpty();
}

public sealed class CreateNewRuleVersionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateNewRuleVersionCommand, Guid>
{
    public async Task<Guid> Handle(CreateNewRuleVersionCommand request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        var newVersion = definition.CreateNewVersion(currentUser.UserId);

        ruleDefinitionRepository.Update(definition);
        ruleDefinitionRepository.Add(newVersion);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newVersion.Id;
    }
}
