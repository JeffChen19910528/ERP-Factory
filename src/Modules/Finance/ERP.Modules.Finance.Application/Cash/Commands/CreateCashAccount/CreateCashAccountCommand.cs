using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashAccountType = global::ERP.Modules.Finance.Domain.Cash.CashAccountType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CreateCashAccount;

public sealed record CreateCashAccountCommand(
    string AccountCode, string AccountName, CashAccountType CashAccountType, Guid LinkedGlAccountId, Guid? CurrencyId,
    string? Custodian, decimal OpeningBalance) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashAccount";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCashAccountCommandValidator : AbstractValidator<CreateCashAccountCommand>
{
    public CreateCashAccountCommandValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.AccountName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LinkedGlAccountId).NotEmpty();
        RuleFor(x => x.OpeningBalance).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateCashAccountCommandHandler(
    ICashAccountRepository cashAccountRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateCashAccountCommand, Guid>
{
    public async Task<Guid> Handle(CreateCashAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cash Account.");

        if (await cashAccountRepository.ExistsWithCodeInCompanyAsync(companyId, request.AccountCode, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_ACCOUNT_CODE_ALREADY_EXISTS", $"Cash Account Code '{request.AccountCode}' already exists in this Company.");
        }

        await CashAccountGlValidation.RequirePostableAccountAsync(accountRepository, companyId, request.LinkedGlAccountId, cancellationToken);

        var cashAccount = CashAccountAggregate.Create(
            currentUser.TenantId, companyId, request.AccountCode, request.AccountName, request.CashAccountType, request.LinkedGlAccountId,
            request.CurrencyId, request.Custodian, request.OpeningBalance, currentUser.UserId);

        cashAccountRepository.Add(cashAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return cashAccount.Id;
    }
}
