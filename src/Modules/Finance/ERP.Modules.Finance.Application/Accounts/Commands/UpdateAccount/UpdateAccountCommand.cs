using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AccountCategory = global::ERP.Modules.Finance.Domain.Accounts.AccountCategory;
using AccountType = global::ERP.Modules.Finance.Domain.Accounts.AccountType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.UpdateAccount;

public sealed record UpdateAccountCommand(
    Guid AccountId, string AccountName, AccountCategory AccountCategory, AccountType AccountType, bool IsPostingAllowed,
    Guid? CurrencyId, string? Remark)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Update";
    public string? EntityId => AccountId.ToString();
}

public sealed class UpdateAccountCommandValidator : AbstractValidator<UpdateAccountCommand>
{
    public UpdateAccountCommandValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.AccountName).NotEmpty();
    }
}

public sealed class UpdateAccountCommandHandler(
    IAccountRepository accountRepository,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateAccountCommand>
{
    public async Task Handle(UpdateAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);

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

        account.Update(
            request.AccountName, request.AccountCategory, request.AccountType, request.IsPostingAllowed, request.CurrencyId,
            request.Remark, currentUser.UserId);

        accountRepository.Update(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
