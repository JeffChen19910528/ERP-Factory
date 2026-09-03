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
using PostingRuleAggregate = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;

namespace ERP.Modules.Finance.Application.PostingRules.Commands.CreatePostingRule;

public sealed record CreatePostingRuleCommand(string EventType, string? Direction, Guid DebitAccountId, Guid CreditAccountId)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "PostingRule";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePostingRuleCommandValidator : AbstractValidator<CreatePostingRuleCommand>
{
    public CreatePostingRuleCommandValidator()
    {
        RuleFor(x => x.EventType).NotEmpty();
        RuleFor(x => x.DebitAccountId).NotEmpty();
        RuleFor(x => x.CreditAccountId).NotEmpty();
    }
}

public sealed class CreatePostingRuleCommandHandler(
    IPostingRuleRepository postingRuleRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePostingRuleCommand, Guid>
{
    public async Task<Guid> Handle(CreatePostingRuleCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Posting Rule.");

        var existingActive = await postingRuleRepository.GetActiveByEventAsync(companyId, request.EventType, request.Direction, cancellationToken);
        if (existingActive is not null)
        {
            throw new BusinessRuleViolationException(
                "POSTING_RULE_ALREADY_ACTIVE_FOR_EVENT",
                $"An Active Posting Rule already exists for Event Type '{request.EventType}' / Direction '{request.Direction}'.");
        }

        await PostingRuleAccountValidation.RequireUsableAccountAsync(accountRepository, request.DebitAccountId, companyId, cancellationToken);
        await PostingRuleAccountValidation.RequireUsableAccountAsync(accountRepository, request.CreditAccountId, companyId, cancellationToken);

        var rule = PostingRuleAggregate.Create(
            currentUser.TenantId, companyId, request.EventType, request.Direction, request.DebitAccountId, request.CreditAccountId,
            currentUser.UserId);

        postingRuleRepository.Add(rule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return rule.Id;
    }
}
