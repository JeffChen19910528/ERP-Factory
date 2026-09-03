using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RuleEngine.Application.RuleDefinitions.Commands.ArchiveRuleDefinition;

public sealed record ArchiveRuleDefinitionCommand(Guid RuleDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RuleEngine";
    public string EntityName => "RuleDefinition";
    public string Action => "Archive";
    public string? EntityId => RuleDefinitionId.ToString();
}

public sealed class ArchiveRuleDefinitionCommandValidator : AbstractValidator<ArchiveRuleDefinitionCommand>
{
    public ArchiveRuleDefinitionCommandValidator() => RuleFor(x => x.RuleDefinitionId).NotEmpty();
}

public sealed class ArchiveRuleDefinitionCommandHandler(
    IRuleDefinitionRepository ruleDefinitionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveRuleDefinitionCommand>
{
    public async Task Handle(ArchiveRuleDefinitionCommand request, CancellationToken cancellationToken)
    {
        var definition = await ruleDefinitionRepository.GetByIdAsync(request.RuleDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("RuleDefinition", request.RuleDefinitionId);

        definition.Archive(currentUser.UserId);
        ruleDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
