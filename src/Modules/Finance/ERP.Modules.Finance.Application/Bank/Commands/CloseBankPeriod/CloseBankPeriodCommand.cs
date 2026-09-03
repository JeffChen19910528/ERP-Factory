using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Bank.BankPeriodClosing;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CloseBankPeriod;

/// <summary>"Bank Closing" - a readiness-gate-only record, one per (BankAccountId, FiscalPeriodId), mirrors
/// CloseCashPeriodCommand's own pattern exactly (docs/specifications/usecases/finance/BankManagement.md,
/// Business Rule 13). Requires a Completed Bank Reconciliation whose own Statement PeriodEndDate already
/// covers the Fiscal Period's own End Date, and no remaining Draft/PendingApproval Bank Transaction for this
/// Bank Account - never rolls a balance forward itself, only locks the period for new postings.</summary>
public sealed record CloseBankPeriodCommand(Guid BankAccountId, Guid FiscalPeriodId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankPeriodClosing";
    public string Action => "Close";
    public string? EntityId => null;
}

public sealed class CloseBankPeriodCommandValidator : AbstractValidator<CloseBankPeriodCommand>
{
    public CloseBankPeriodCommandValidator()
    {
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class CloseBankPeriodCommandHandler(
    IBankPeriodClosingRepository bankPeriodClosingRepository, IBankAccountRepository bankAccountRepository,
    IBankReconciliationRepository bankReconciliationRepository, IBankStatementRepository bankStatementRepository,
    IBankTransactionRepository bankTransactionRepository, IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CloseBankPeriodCommand, Guid>
{
    public async Task<Guid> Handle(CloseBankPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to close a Bank Period.");

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);
        bankAccount.EnsureBelongsToCompany(companyId);

        if (await bankPeriodClosingRepository.ExistsAsync(companyId, request.BankAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_ALREADY_CLOSED", "This Bank Account's Fiscal Period is already Closed.");
        }

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);
        var period = fiscalYear.Periods.First(p => p.Id == request.FiscalPeriodId);

        var latestCompleted = await bankReconciliationRepository.GetLatestCompletedAsync(companyId, request.BankAccountId, cancellationToken);
        if (latestCompleted is null)
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_CLOSING_RECONCILIATION_REQUIRED",
                "A Completed Bank Reconciliation covering this Fiscal Period's End Date is required before Closing.");
        }

        var latestStatement = await bankStatementRepository.GetByIdAsync(latestCompleted.StatementId, cancellationToken)
            ?? throw new EntityNotFoundException("BankStatement", latestCompleted.StatementId);

        if (latestStatement.PeriodEndDate < period.EndDate)
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_CLOSING_RECONCILIATION_REQUIRED",
                "A Completed Bank Reconciliation covering this Fiscal Period's End Date is required before Closing.");
        }

        if (await bankTransactionRepository.HasOpenTransactionsAsync(companyId, request.BankAccountId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_CLOSING_OPEN_TRANSACTIONS_EXIST",
                "Every Bank Transaction for this Bank Account must be Posted, Rejected, or Reversed before Closing.");
        }

        var closing = BankPeriodClosingAggregate.Create(
            currentUser.TenantId, companyId, request.BankAccountId, request.FiscalPeriodId, latestCompleted.StatementBalance, currentUser.UserId);

        bankPeriodClosingRepository.Add(closing);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return closing.Id;
    }
}
