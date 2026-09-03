using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.SubmitBankTransaction;

public sealed record SubmitBankTransactionCommand(Guid BankTransactionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankTransaction";
    public string Action => "Submit";
    public string? EntityId => BankTransactionId.ToString();
}

public sealed class SubmitBankTransactionCommandValidator : AbstractValidator<SubmitBankTransactionCommand>
{
    public SubmitBankTransactionCommandValidator() => RuleFor(x => x.BankTransactionId).NotEmpty();
}

/// <summary>Submitting a Bank Transaction starts an approval instance in the Workflow module - this handler
/// never decides Approve/Reject itself, mirroring SubmitCashTransactionCommandHandler exactly
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 4).</summary>
public sealed class SubmitBankTransactionCommandHandler(
    IBankTransactionRepository bankTransactionRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitBankTransactionCommand>
{
    private const string DocumentType = "BankTransactionApproval";
    private const string TargetModule = "Finance.BankTransaction";

    public async Task Handle(SubmitBankTransactionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transaction = await bankTransactionRepository.GetByIdAsync(request.BankTransactionId, cancellationToken)
            ?? throw new EntityNotFoundException("BankTransaction", request.BankTransactionId);

        transaction.EnsureBelongsToCompany(companyId);
        transaction.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(
            DocumentType, TargetModule, transaction.Id.ToString(), cancellationToken);
        transaction.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        bankTransactionRepository.Update(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
