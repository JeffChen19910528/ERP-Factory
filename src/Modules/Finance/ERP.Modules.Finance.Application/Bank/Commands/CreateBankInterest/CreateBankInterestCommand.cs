using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;
using BankTransactionType = global::ERP.Modules.Finance.Domain.Bank.BankTransactionType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CreateBankInterest;

/// <summary>A manual Bank Interest (interest earned, money in) - Draft only, Submit starts Workflow approval
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 2/4). CounterpartAccountId is
/// typically an Interest Income Account.</summary>
public sealed record CreateBankInterestCommand(
    string TransactionNumber, Guid BankAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankTransaction";
    public string Action => "CreateInterest";
    public string? EntityId => null;
}

public sealed class CreateBankInterestCommandValidator : AbstractValidator<CreateBankInterestCommand>
{
    public CreateBankInterestCommandValidator()
    {
        RuleFor(x => x.TransactionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.CounterpartAccountId).NotEmpty();
    }
}

public sealed class CreateBankInterestCommandHandler(
    IBankTransactionRepository bankTransactionRepository, IBankAccountRepository bankAccountRepository, IAccountRepository accountRepository,
    IFiscalYearRepository fiscalYearRepository, IBankPeriodClosingRepository bankPeriodClosingRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBankInterestCommand, Guid>
{
    public async Task<Guid> Handle(CreateBankInterestCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bank Interest transaction.");

        if (await bankTransactionRepository.ExistsWithNumberInCompanyAsync(companyId, request.TransactionNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_TRANSACTION_NUMBER_ALREADY_EXISTS", $"Bank Transaction Number '{request.TransactionNumber}' already exists in this Company.");
        }

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);

        bankAccount.EnsureBelongsToCompany(companyId);
        bankAccount.EnsurePostingAllowed();

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        if (await bankPeriodClosingRepository.ExistsAsync(companyId, request.BankAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_ALREADY_CLOSED", "This Bank Account's own Fiscal Period has already been Closed by a BankPeriodClosing.");
        }

        await BankAccountGlValidation.RequirePostableAccountAsync(accountRepository, companyId, request.CounterpartAccountId, cancellationToken);

        var transaction = BankTransactionAggregate.Create(
            currentUser.TenantId, companyId, request.TransactionNumber, request.BankAccountId, BankTransactionType.Interest, request.Amount,
            request.TransactionDate, request.FiscalPeriodId, request.Description, request.CounterpartAccountId,
            counterpartBankAccountId: null, transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null, currentUser.UserId);

        bankTransactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
