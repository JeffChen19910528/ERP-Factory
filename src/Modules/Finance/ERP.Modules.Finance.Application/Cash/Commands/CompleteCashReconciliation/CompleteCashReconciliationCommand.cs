using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CompleteCashReconciliation;

/// <summary>Asserts the cleared Lines reconcile to the Statement Balance, transitions Draft -> Completed,
/// then marks every cleared Line's own Cash Transaction Reconciled (docs/specifications/usecases/finance/
/// CashManagement.md, Business Rule 7) - the one cross-aggregate side effect this feature performs, applied
/// only after CashReconciliation.Complete itself succeeds.</summary>
public sealed record CompleteCashReconciliationCommand(Guid CashReconciliationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashReconciliation";
    public string Action => "Complete";
    public string? EntityId => CashReconciliationId.ToString();
}

public sealed class CompleteCashReconciliationCommandValidator : AbstractValidator<CompleteCashReconciliationCommand>
{
    public CompleteCashReconciliationCommandValidator() => RuleFor(x => x.CashReconciliationId).NotEmpty();
}

public sealed class CompleteCashReconciliationCommandHandler(
    ICashReconciliationRepository cashReconciliationRepository, ICashTransactionRepository cashTransactionRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteCashReconciliationCommand>
{
    public async Task Handle(CompleteCashReconciliationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await cashReconciliationRepository.GetByIdAsync(request.CashReconciliationId, cancellationToken)
            ?? throw new EntityNotFoundException("CashReconciliation", request.CashReconciliationId);

        reconciliation.EnsureBelongsToCompany(companyId);
        reconciliation.Complete(currentUser.UserId);

        foreach (var transactionId in reconciliation.ClearedTransactionIds())
        {
            var transaction = await cashTransactionRepository.GetByIdAsync(transactionId, cancellationToken)
                ?? throw new EntityNotFoundException("CashTransaction", transactionId);

            transaction.MarkReconciled(reconciliation.Id, currentUser.UserId);
            cashTransactionRepository.Update(transaction);
        }

        cashReconciliationRepository.Update(reconciliation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
