using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.SubmitCashTransaction;

public sealed record SubmitCashTransactionCommand(Guid CashTransactionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashTransaction";
    public string Action => "Submit";
    public string? EntityId => CashTransactionId.ToString();
}

public sealed class SubmitCashTransactionCommandValidator : AbstractValidator<SubmitCashTransactionCommand>
{
    public SubmitCashTransactionCommandValidator() => RuleFor(x => x.CashTransactionId).NotEmpty();
}

/// <summary>Submitting a Cash Transaction starts an approval instance in the Workflow module - this handler
/// never decides Approve/Reject itself, mirroring SubmitVoucherCommandHandler exactly
/// (docs/specifications/usecases/finance/CashManagement.md, Business Rule 3).</summary>
public sealed class SubmitCashTransactionCommandHandler(
    ICashTransactionRepository cashTransactionRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitCashTransactionCommand>
{
    private const string DocumentType = "CashTransactionApproval";
    private const string TargetModule = "Finance.CashTransaction";

    public async Task Handle(SubmitCashTransactionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transaction = await cashTransactionRepository.GetByIdAsync(request.CashTransactionId, cancellationToken)
            ?? throw new EntityNotFoundException("CashTransaction", request.CashTransactionId);

        transaction.EnsureBelongsToCompany(companyId);
        transaction.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(
            DocumentType, TargetModule, transaction.Id.ToString(), cancellationToken);
        transaction.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        cashTransactionRepository.Update(transaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
