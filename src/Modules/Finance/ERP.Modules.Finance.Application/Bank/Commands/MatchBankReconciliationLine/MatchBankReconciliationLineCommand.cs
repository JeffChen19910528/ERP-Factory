using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankTransactionStatus = global::ERP.Modules.Finance.Domain.Bank.BankTransactionStatus;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.MatchBankReconciliationLine;

/// <summary>Manual Match - lets a Treasury Clerk pair a still-Unmatched Statement Line to a specific Posted
/// Bank Transaction by hand (docs/specifications/usecases/finance/BankManagement.md, Business Rule 9, Draft
/// Reconciliation only).</summary>
public sealed record MatchBankReconciliationLineCommand(Guid BankReconciliationId, Guid BankStatementLineId, Guid BankTransactionId)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankReconciliation";
    public string Action => "MatchLine";
    public string? EntityId => BankReconciliationId.ToString();
}

public sealed class MatchBankReconciliationLineCommandValidator : AbstractValidator<MatchBankReconciliationLineCommand>
{
    public MatchBankReconciliationLineCommandValidator()
    {
        RuleFor(x => x.BankReconciliationId).NotEmpty();
        RuleFor(x => x.BankStatementLineId).NotEmpty();
        RuleFor(x => x.BankTransactionId).NotEmpty();
    }
}

public sealed class MatchBankReconciliationLineCommandHandler(
    IBankReconciliationRepository bankReconciliationRepository, IBankTransactionRepository bankTransactionRepository,
    IBankStatementRepository bankStatementRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<MatchBankReconciliationLineCommand>
{
    public async Task Handle(MatchBankReconciliationLineCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await bankReconciliationRepository.GetByIdAsync(request.BankReconciliationId, cancellationToken)
            ?? throw new EntityNotFoundException("BankReconciliation", request.BankReconciliationId);
        reconciliation.EnsureBelongsToCompany(companyId);

        var transaction = await bankTransactionRepository.GetByIdAsync(request.BankTransactionId, cancellationToken)
            ?? throw new EntityNotFoundException("BankTransaction", request.BankTransactionId);
        transaction.EnsureBelongsToCompany(companyId);

        if (transaction.Status != BankTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException(
                "BANK_RECONCILIATION_LINE_TRANSACTION_NOT_POSTED", "Only a Posted Bank Transaction can be matched to a Statement Line.");
        }

        var statement = await bankStatementRepository.GetByIdAsync(reconciliation.StatementId, cancellationToken)
            ?? throw new EntityNotFoundException("BankStatement", reconciliation.StatementId);

        reconciliation.MatchLine(request.BankStatementLineId, request.BankTransactionId, currentUser.UserId);
        statement.MarkLineMatched(request.BankStatementLineId, request.BankTransactionId);

        bankReconciliationRepository.Update(reconciliation);
        bankStatementRepository.Update(statement);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
