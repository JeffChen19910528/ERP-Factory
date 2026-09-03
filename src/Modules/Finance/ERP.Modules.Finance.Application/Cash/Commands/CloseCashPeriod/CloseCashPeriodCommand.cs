using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Cash.CashPeriodClosing;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CloseCashPeriod;

/// <summary>"Cash Closing" - a readiness-gate-only record, one per (CashAccountId, FiscalPeriodId), mirrors
/// PrepareFiscalYearClosingCommand's own pattern exactly (docs/specifications/usecases/finance/
/// CashManagement.md, "Cash Closing"). Requires a Completed Cash Reconciliation whose own Statement Date
/// already covers the Fiscal Period's own End Date, and no remaining Draft/PendingApproval Cash Transaction
/// for this Cash Account - never rolls a balance forward itself, only locks the period for new postings.</summary>
public sealed record CloseCashPeriodCommand(Guid CashAccountId, Guid FiscalPeriodId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashPeriodClosing";
    public string Action => "Close";
    public string? EntityId => null;
}

public sealed class CloseCashPeriodCommandValidator : AbstractValidator<CloseCashPeriodCommand>
{
    public CloseCashPeriodCommandValidator()
    {
        RuleFor(x => x.CashAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class CloseCashPeriodCommandHandler(
    ICashPeriodClosingRepository cashPeriodClosingRepository, ICashAccountRepository cashAccountRepository,
    ICashReconciliationRepository cashReconciliationRepository, ICashTransactionRepository cashTransactionRepository,
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CloseCashPeriodCommand, Guid>
{
    public async Task<Guid> Handle(CloseCashPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to close a Cash Period.");

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);
        cashAccount.EnsureBelongsToCompany(companyId);

        if (await cashPeriodClosingRepository.ExistsAsync(companyId, request.CashAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_ALREADY_CLOSED", "This Cash Account's Fiscal Period is already Closed.");
        }

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);
        var period = fiscalYear.Periods.First(p => p.Id == request.FiscalPeriodId);

        var latestCompleted = await cashReconciliationRepository.GetLatestCompletedAsync(companyId, request.CashAccountId, cancellationToken);
        if (latestCompleted is null || latestCompleted.StatementDate < period.EndDate)
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_CLOSING_RECONCILIATION_REQUIRED",
                "A Completed Cash Reconciliation covering this Fiscal Period's End Date is required before Closing.");
        }

        if (await cashTransactionRepository.HasOpenTransactionsAsync(companyId, request.CashAccountId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_CLOSING_OPEN_TRANSACTIONS_EXIST",
                "Every Cash Transaction for this Cash Account must be Posted, Rejected, or Reversed before Closing.");
        }

        var closing = CashPeriodClosingAggregate.Create(
            currentUser.TenantId, companyId, request.CashAccountId, request.FiscalPeriodId, latestCompleted.ClearedBalance, currentUser.UserId);

        cashPeriodClosingRepository.Add(closing);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return closing.Id;
    }
}
