using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CreateCashPayment;

/// <summary>A manual Cash Payment (money out) - Draft only, Submit starts Workflow approval
/// (docs/specifications/usecases/finance/CashManagement.md, Business Rule 3). AP's own automatic Cash
/// Payment (from RecordSupplierInvoicePayment) does not go through this command - it calls
/// CashTransactionAggregate.Create/CashPostingService directly and Posts immediately, since the Supplier
/// Invoice's own approval already authorized it.</summary>
public sealed record CreateCashPaymentCommand(
    string TransactionNumber, Guid CashAccountId, decimal Amount, DateOnly TransactionDate, Guid FiscalPeriodId, string Description,
    Guid CounterpartAccountId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashTransaction";
    public string Action => "CreatePayment";
    public string? EntityId => null;
}

public sealed class CreateCashPaymentCommandValidator : AbstractValidator<CreateCashPaymentCommand>
{
    public CreateCashPaymentCommandValidator()
    {
        RuleFor(x => x.TransactionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CashAccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.CounterpartAccountId).NotEmpty();
    }
}

public sealed class CreateCashPaymentCommandHandler(
    ICashTransactionRepository cashTransactionRepository, ICashAccountRepository cashAccountRepository, IAccountRepository accountRepository,
    IFiscalYearRepository fiscalYearRepository, ICashPeriodClosingRepository cashPeriodClosingRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCashPaymentCommand, Guid>
{
    public async Task<Guid> Handle(CreateCashPaymentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cash Payment.");

        if (await cashTransactionRepository.ExistsWithNumberInCompanyAsync(companyId, request.TransactionNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_TRANSACTION_NUMBER_ALREADY_EXISTS", $"Cash Transaction Number '{request.TransactionNumber}' already exists in this Company.");
        }

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.EnsurePostingAllowed();

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        if (await cashPeriodClosingRepository.ExistsAsync(companyId, request.CashAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_ALREADY_CLOSED", "This Cash Account's own Fiscal Period has already been Closed by a CashPeriodClosing.");
        }

        await CashAccountGlValidation.RequirePostableAccountAsync(accountRepository, companyId, request.CounterpartAccountId, cancellationToken);

        var transaction = CashTransactionAggregate.Create(
            currentUser.TenantId, companyId, request.TransactionNumber, request.CashAccountId, CashTransactionType.Payment, request.Amount,
            request.TransactionDate, request.FiscalPeriodId, request.Description, request.CounterpartAccountId, counterpartCashAccountId: null,
            transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null, isIncrease: false, currentUser.UserId);

        cashTransactionRepository.Add(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
