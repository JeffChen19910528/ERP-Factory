using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;

public sealed record CreateAccountCommand(
    string AccountCode, string AccountName, AccountGroup AccountGroup, AccountCategory AccountCategory, AccountType AccountType,
    Guid? ParentAccountId, bool IsPostingAllowed, Guid? CurrencyId, DateOnly EffectiveDate, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty();
        RuleFor(x => x.AccountName).NotEmpty();
        RuleFor(x => x.EffectiveDate).NotEmpty();
    }
}

public sealed class CreateAccountCommandHandler(
    IAccountRepository accountRepository,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateAccountCommand, Guid>
{
    public async Task<Guid> Handle(CreateAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create an Account.");

        AccountGroup? parentAccountGroup = null;
        if (request.ParentAccountId.HasValue)
        {
            var parent = await accountRepository.GetByIdAsync(request.ParentAccountId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Account", request.ParentAccountId.Value);

            if (parent.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Account", request.ParentAccountId.Value);
            }

            parentAccountGroup = parent.AccountGroup;
        }

        if (await accountRepository.ExistsWithCodeInCompanyAsync(companyId, request.AccountCode, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "ACCOUNT_CODE_ALREADY_EXISTS", $"Account Code '{request.AccountCode}' already exists in this Company.");
        }

        if (request.CurrencyId.HasValue)
        {
            var currency = await currencyValidationService.GetAsync(request.CurrencyId.Value, cancellationToken);
            if (!currency.Exists)
            {
                throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
            }

            if (!currency.IsActive)
            {
                throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be Active.");
            }
        }

        var account = AccountAggregate.Create(
            currentUser.TenantId, companyId, request.AccountCode, request.AccountName, request.AccountGroup, request.AccountCategory,
            request.AccountType, request.ParentAccountId, parentAccountGroup, request.IsPostingAllowed, request.CurrencyId,
            request.EffectiveDate, request.Remark, currentUser.UserId);

        accountRepository.Add(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return account.Id;
    }
}
