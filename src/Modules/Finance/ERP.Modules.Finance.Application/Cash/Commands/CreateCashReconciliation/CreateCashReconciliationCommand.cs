using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashReconciliationAggregate = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CreateCashReconciliation;

/// <summary>Builds a Draft Cash Reconciliation with one candidate Line per Posted, not-yet-reconciled Cash
/// Transaction as of the Statement Date (docs/specifications/usecases/finance/CashManagement.md, Business
/// Rule 7). OpeningBalance is the latest Completed Reconciliation's own ClearedBalance for this Cash
/// Account, or the Cash Account's own OpeningBalance if none exists yet.</summary>
public sealed record CreateCashReconciliationCommand(Guid CashAccountId, DateOnly StatementDate, decimal StatementBalance)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashReconciliation";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCashReconciliationCommandValidator : AbstractValidator<CreateCashReconciliationCommand>
{
    public CreateCashReconciliationCommandValidator()
    {
        RuleFor(x => x.CashAccountId).NotEmpty();
    }
}

public sealed class CreateCashReconciliationCommandHandler(
    ICashReconciliationRepository cashReconciliationRepository, ICashAccountRepository cashAccountRepository,
    ICashTransactionRepository cashTransactionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateCashReconciliationCommand, Guid>
{
    public async Task<Guid> Handle(CreateCashReconciliationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cash Reconciliation.");

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);

        var latestCompleted = await cashReconciliationRepository.GetLatestCompletedAsync(companyId, request.CashAccountId, cancellationToken);
        var openingBalance = latestCompleted?.ClearedBalance ?? cashAccount.OpeningBalance;

        var unreconciled = await cashTransactionRepository.GetUnreconciledPostedAsync(
            companyId, request.CashAccountId, request.StatementDate, cancellationToken);

        var candidates = unreconciled.Select(t => (t.Id, t.SignedAmount)).ToList();

        var reconciliation = CashReconciliationAggregate.Create(
            currentUser.TenantId, companyId, request.CashAccountId, request.StatementDate, openingBalance, request.StatementBalance,
            candidates, currentUser.UserId);

        cashReconciliationRepository.Add(reconciliation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reconciliation.Id;
    }
}
