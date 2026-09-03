using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.PostingRules.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;

namespace ERP.Modules.Finance.Application.PostingRules.Commands.DeactivatePostingRule;

public sealed record DeactivatePostingRuleCommand(Guid Id) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "PostingRule";
    public string Action => "Deactivate";
    public string? EntityId => Id.ToString();
}

public sealed class DeactivatePostingRuleCommandValidator : AbstractValidator<DeactivatePostingRuleCommand>
{
    public DeactivatePostingRuleCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class DeactivatePostingRuleCommandHandler(
    IPostingRuleRepository postingRuleRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivatePostingRuleCommand>
{
    public async Task Handle(DeactivatePostingRuleCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rule = await postingRuleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("PostingRule", request.Id);

        rule.EnsureBelongsToCompany(companyId);
        rule.Deactivate(currentUser.UserId);

        postingRuleRepository.Update(rule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
