using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CreateBankAccount;

public sealed record CreateBankAccountCommand(
    string AccountCode, string AccountName, string BankName, string? BranchName, string AccountNumber, string? Iban, string? SwiftCode,
    Guid LinkedGlAccountId, Guid? CurrencyId, decimal OpeningBalance, DateOnly OpeningBalanceDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankAccount";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBankAccountCommandValidator : AbstractValidator<CreateBankAccountCommand>
{
    public CreateBankAccountCommandValidator()
    {
        RuleFor(x => x.AccountCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.AccountName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AccountNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LinkedGlAccountId).NotEmpty();
        RuleFor(x => x.OpeningBalance).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateBankAccountCommandHandler(
    IBankAccountRepository bankAccountRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateBankAccountCommand, Guid>
{
    public async Task<Guid> Handle(CreateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bank Account.");

        if (await bankAccountRepository.ExistsWithCodeInCompanyAsync(companyId, request.AccountCode, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_ACCOUNT_CODE_ALREADY_EXISTS", $"Bank Account Code '{request.AccountCode}' already exists in this Company.");
        }

        await BankAccountGlValidation.RequirePostableAccountAsync(accountRepository, companyId, request.LinkedGlAccountId, cancellationToken);

        var bankAccount = BankAccountAggregate.Create(
            currentUser.TenantId, companyId, request.AccountCode, request.AccountName, request.BankName, request.BranchName,
            request.AccountNumber, request.Iban, request.SwiftCode, request.LinkedGlAccountId, request.CurrencyId, request.OpeningBalance,
            request.OpeningBalanceDate, currentUser.UserId);

        bankAccountRepository.Add(bankAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return bankAccount.Id;
    }
}
