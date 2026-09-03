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
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliationAdjustment;

/// <summary>Reconciliation Adjustment - resolves a Statement Line with no plausible matching Bank Transaction
/// (a bank-initiated Fee/Interest never separately recorded, or a bank error) by creating a real, Posted
/// Bank Transaction through BankPostingService (never a balance edit with no accounting trail,
/// docs/specifications/usecases/finance/BankManagement.md, Business Rule 10, Draft Reconciliation only).
/// TransactionType is inferred from the Statement Line's own sign: negative (money out) -> Fee, positive
/// (money in) -> Interest.</summary>
public sealed record CreateBankReconciliationAdjustmentCommand(
    Guid BankReconciliationId, Guid BankStatementLineId, string TransactionNumber, Guid CounterpartAccountId, Guid FiscalPeriodId)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankReconciliation";
    public string Action => "CreateAdjustment";
    public string? EntityId => BankReconciliationId.ToString();
}

public sealed class CreateBankReconciliationAdjustmentCommandValidator : AbstractValidator<CreateBankReconciliationAdjustmentCommand>
{
    public CreateBankReconciliationAdjustmentCommandValidator()
    {
        RuleFor(x => x.BankReconciliationId).NotEmpty();
        RuleFor(x => x.BankStatementLineId).NotEmpty();
        RuleFor(x => x.TransactionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.CounterpartAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class CreateBankReconciliationAdjustmentCommandHandler(
    IBankReconciliationRepository bankReconciliationRepository, IBankStatementRepository bankStatementRepository,
    IBankAccountRepository bankAccountRepository, IBankTransactionRepository bankTransactionRepository, IAccountRepository accountRepository,
    IFiscalYearRepository fiscalYearRepository, IBankPeriodClosingRepository bankPeriodClosingRepository, BankPostingService postingService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreateBankReconciliationAdjustmentCommand, Guid>
{
    public async Task<Guid> Handle(CreateBankReconciliationAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bank Reconciliation Adjustment.");

        var reconciliation = await bankReconciliationRepository.GetByIdAsync(request.BankReconciliationId, cancellationToken)
            ?? throw new EntityNotFoundException("BankReconciliation", request.BankReconciliationId);
        reconciliation.EnsureBelongsToCompany(companyId);

        var statement = await bankStatementRepository.GetByIdAsync(reconciliation.StatementId, cancellationToken)
            ?? throw new EntityNotFoundException("BankStatement", reconciliation.StatementId);

        var line = statement.Lines.FirstOrDefault(l => l.Id == request.BankStatementLineId)
            ?? throw new EntityNotFoundException("BankStatementLine", request.BankStatementLineId);

        var bankAccount = await bankAccountRepository.GetByIdAsync(reconciliation.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", reconciliation.BankAccountId);

        if (await bankTransactionRepository.ExistsWithNumberInCompanyAsync(companyId, request.TransactionNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_TRANSACTION_NUMBER_ALREADY_EXISTS", $"Bank Transaction Number '{request.TransactionNumber}' already exists in this Company.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        if (await bankPeriodClosingRepository.ExistsAsync(companyId, reconciliation.BankAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_ALREADY_CLOSED", "This Bank Account's own Fiscal Period has already been Closed by a BankPeriodClosing.");
        }

        await BankAccountGlValidation.RequirePostableAccountAsync(accountRepository, companyId, request.CounterpartAccountId, cancellationToken);

        var transactionType = line.Amount < 0 ? BankTransactionType.Fee : BankTransactionType.Interest;

        var transaction = BankTransactionAggregate.Create(
            currentUser.TenantId, companyId, request.TransactionNumber, reconciliation.BankAccountId, transactionType, Math.Abs(line.Amount),
            line.LineDate, request.FiscalPeriodId, line.Description, request.CounterpartAccountId, counterpartBankAccountId: null,
            transferGroupId: null, sourceReferenceType: "Finance.BankReconciliation", sourceReferenceId: reconciliation.Id, currentUser.UserId);

        var (debitAccountId, creditAccountId) = transaction.IsIncrease
            ? (bankAccount.LinkedGlAccountId, request.CounterpartAccountId)
            : (request.CounterpartAccountId, bankAccount.LinkedGlAccountId);

        var voucherId = await postingService.PostTwoLineVoucherAsync(
            request.TransactionNumber, VoucherType.Journal, request.FiscalPeriodId, line.LineDate, line.Description, debitAccountId,
            creditAccountId, transaction.Amount, currentUser.UserId, cancellationToken);

        transaction.Post(voucherId, currentUser.UserId);
        bankTransactionRepository.Add(transaction);

        reconciliation.AttachAdjustment(request.BankStatementLineId, transaction.Id, currentUser.UserId);
        statement.MarkLineAdjusted(request.BankStatementLineId, transaction.Id);

        bankReconciliationRepository.Update(reconciliation);
        bankStatementRepository.Update(statement);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}
