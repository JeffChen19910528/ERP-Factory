using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.Commands.SubmitStockTransfer;

public sealed record SubmitStockTransferCommand(Guid StockTransferId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockTransfer";
    public string Action => "Submit";
    public string? EntityId => StockTransferId.ToString();
}

public sealed class SubmitStockTransferCommandValidator : AbstractValidator<SubmitStockTransferCommand>
{
    public SubmitStockTransferCommandValidator() => RuleFor(x => x.StockTransferId).NotEmpty();
}

/// <summary>
/// Submitting a Stock Transfer starts an approval instance in the Workflow module - this handler never
/// decides approval itself. The resulting WorkflowInstanceId is attached to the request so
/// StockTransferWorkflowOutcomeHandler can later match the Workflow module's ApprovalOutcomeAnnounced
/// notification back to this document.
/// </summary>
public sealed class SubmitStockTransferCommandHandler(
    IStockTransferRepository transferRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitStockTransferCommand>
{
    private const string DocumentType = "StockTransferApproval";
    private const string TargetModule = "Inventory.StockTransfer";

    public async Task Handle(SubmitStockTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transfer = await transferRepository.GetByIdAsync(request.StockTransferId, cancellationToken)
            ?? throw new EntityNotFoundException("StockTransfer", request.StockTransferId);

        transfer.EnsureBelongsToCompany(companyId);
        transfer.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, transfer.Id.ToString(), cancellationToken);
        transfer.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        transferRepository.Update(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
