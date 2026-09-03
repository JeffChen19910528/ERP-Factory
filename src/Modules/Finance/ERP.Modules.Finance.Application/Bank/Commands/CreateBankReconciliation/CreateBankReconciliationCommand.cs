using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankReconciliationAggregate = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;
using BankStatementLineMatchCandidate = global::ERP.Modules.Finance.Domain.Bank.BankStatementLineMatchCandidate;
using BankStatementLineMatchStatus = global::ERP.Modules.Finance.Domain.Bank.BankStatementLineMatchStatus;
using BankTransactionMatchCandidate = global::ERP.Modules.Finance.Domain.Bank.BankTransactionMatchCandidate;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliation;

/// <summary>Builds a Draft Bank Reconciliation, running auto-match across the Statement's own Unmatched Lines
/// against this Bank Account's Posted, not-yet-reconciled Bank Transactions (docs/specifications/usecases/
/// finance/BankManagement.md, Business Rule 9). OpeningBalance is the latest Completed Reconciliation's own
/// ClearedBalance for this Bank Account, or the Bank Account's own OpeningBalance if none exists yet.
/// StatementBalance is copied from the Statement's own ClosingBalance.</summary>
public sealed record CreateBankReconciliationCommand(Guid BankAccountId, Guid StatementId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankReconciliation";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBankReconciliationCommandValidator : AbstractValidator<CreateBankReconciliationCommand>
{
    public CreateBankReconciliationCommandValidator()
    {
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.StatementId).NotEmpty();
    }
}

public sealed class CreateBankReconciliationCommandHandler(
    IBankReconciliationRepository bankReconciliationRepository, IBankAccountRepository bankAccountRepository,
    IBankStatementRepository bankStatementRepository, IBankTransactionRepository bankTransactionRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBankReconciliationCommand, Guid>
{
    public async Task<Guid> Handle(CreateBankReconciliationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bank Reconciliation.");

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);
        bankAccount.EnsureBelongsToCompany(companyId);

        var statement = await bankStatementRepository.GetByIdAsync(request.StatementId, cancellationToken)
            ?? throw new EntityNotFoundException("BankStatement", request.StatementId);
        statement.EnsureBelongsToCompany(companyId);

        if (statement.BankAccountId != request.BankAccountId)
        {
            throw new BusinessRuleViolationException(
                "BANK_RECONCILIATION_STATEMENT_ACCOUNT_MISMATCH", "The Bank Statement does not belong to this Bank Account.");
        }

        var latestCompleted = await bankReconciliationRepository.GetLatestCompletedAsync(companyId, request.BankAccountId, cancellationToken);
        var openingBalance = latestCompleted?.StatementBalance ?? bankAccount.OpeningBalance;

        var unmatchedLines = statement.Lines
            .Where(l => l.MatchStatus == BankStatementLineMatchStatus.Unmatched)
            .Select(l => new BankStatementLineMatchCandidate(l.Id, l.LineDate, l.Amount, l.ExternalReference))
            .ToList();

        var unreconciledTransactions = await bankTransactionRepository.GetUnreconciledPostedAsync(
            companyId, request.BankAccountId, statement.PeriodEndDate, cancellationToken);

        var candidateTransactions = unreconciledTransactions
            .Select(t => new BankTransactionMatchCandidate(t.Id, t.TransactionDate, t.SignedAmount, t.TransactionNumber))
            .ToList();

        var reconciliation = BankReconciliationAggregate.Create(
            currentUser.TenantId, companyId, request.BankAccountId, request.StatementId, openingBalance, statement.ClosingBalance,
            unmatchedLines, candidateTransactions, currentUser.UserId);

        foreach (var line in reconciliation.Lines.Where(l => l.BankTransactionId is not null))
        {
            statement.MarkLineMatched(line.BankStatementLineId, line.BankTransactionId!.Value);
        }

        bankReconciliationRepository.Add(reconciliation);
        bankStatementRepository.Update(statement);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reconciliation.Id;
    }
}
