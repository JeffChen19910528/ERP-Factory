using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CompleteBankReconciliation;

/// <summary>Asserts the cleared Lines reconcile to the Statement Balance, transitions Draft -> Completed,
/// then marks every cleared Line's own matched Bank Transaction Reconciled (docs/specifications/usecases/
/// finance/BankManagement.md, Business Rule 11) - the one cross-aggregate side effect this feature performs,
/// applied only after BankReconciliation.Complete itself succeeds.</summary>
public sealed record CompleteBankReconciliationCommand(Guid BankReconciliationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankReconciliation";
    public string Action => "Complete";
    public string? EntityId => BankReconciliationId.ToString();
}

public sealed class CompleteBankReconciliationCommandValidator : AbstractValidator<CompleteBankReconciliationCommand>
{
    public CompleteBankReconciliationCommandValidator() => RuleFor(x => x.BankReconciliationId).NotEmpty();
}

public sealed class CompleteBankReconciliationCommandHandler(
    IBankReconciliationRepository bankReconciliationRepository, IBankTransactionRepository bankTransactionRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteBankReconciliationCommand>
{
    public async Task Handle(CompleteBankReconciliationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await bankReconciliationRepository.GetByIdAsync(request.BankReconciliationId, cancellationToken)
            ?? throw new EntityNotFoundException("BankReconciliation", request.BankReconciliationId);
        reconciliation.EnsureBelongsToCompany(companyId);

        var clearedMatches = reconciliation.ClearedMatches();

        var transactionSignedAmounts = new Dictionary<Guid, decimal>();
        var loadedTransactions = new Dictionary<Guid, global::ERP.Modules.Finance.Domain.Bank.BankTransaction>();

        foreach (var (bankTransactionId, _) in clearedMatches)
        {
            var transaction = await bankTransactionRepository.GetByIdAsync(bankTransactionId, cancellationToken)
                ?? throw new EntityNotFoundException("BankTransaction", bankTransactionId);

            loadedTransactions[bankTransactionId] = transaction;
            transactionSignedAmounts[bankTransactionId] = transaction.SignedAmount;
        }

        reconciliation.Complete(transactionSignedAmounts, currentUser.UserId);

        foreach (var (bankTransactionId, bankStatementLineId) in clearedMatches)
        {
            var transaction = loadedTransactions[bankTransactionId];
            transaction.MarkReconciled(bankStatementLineId, currentUser.UserId);
            bankTransactionRepository.Update(transaction);
        }

        bankReconciliationRepository.Update(reconciliation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
