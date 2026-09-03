using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.PostingRules.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;

namespace ERP.Modules.Finance.Application.PostingRules.Commands.UpdatePostingRule;

public sealed record UpdatePostingRuleCommand(Guid Id, Guid DebitAccountId, Guid CreditAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "PostingRule";
    public string Action => "Update";
    public string? EntityId => Id.ToString();
}

public sealed class UpdatePostingRuleCommandValidator : AbstractValidator<UpdatePostingRuleCommand>
{
    public UpdatePostingRuleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DebitAccountId).NotEmpty();
        RuleFor(x => x.CreditAccountId).NotEmpty();
    }
}

public sealed class UpdatePostingRuleCommandHandler(
    IPostingRuleRepository postingRuleRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdatePostingRuleCommand>
{
    public async Task Handle(UpdatePostingRuleCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rule = await postingRuleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("PostingRule", request.Id);

        rule.EnsureBelongsToCompany(companyId);

        await PostingRuleAccountValidation.RequireUsableAccountAsync(accountRepository, request.DebitAccountId, companyId, cancellationToken);
        await PostingRuleAccountValidation.RequireUsableAccountAsync(accountRepository, request.CreditAccountId, companyId, cancellationToken);

        rule.Update(request.DebitAccountId, request.CreditAccountId, currentUser.UserId);

        postingRuleRepository.Update(rule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
