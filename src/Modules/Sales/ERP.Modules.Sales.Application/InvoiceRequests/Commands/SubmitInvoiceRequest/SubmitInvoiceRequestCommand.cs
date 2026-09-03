using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using InvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Commands.SubmitInvoiceRequest;

public sealed record SubmitInvoiceRequestCommand(Guid InvoiceRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "InvoiceRequest";
    public string Action => "Submit";
    public string? EntityId => InvoiceRequestId.ToString();
}

public sealed class SubmitInvoiceRequestCommandValidator : AbstractValidator<SubmitInvoiceRequestCommand>
{
    public SubmitInvoiceRequestCommandValidator() => RuleFor(x => x.InvoiceRequestId).NotEmpty();
}

/// <summary>
/// Submitting an Invoice Request starts an approval instance in the Workflow module
/// (docs/specifications/workflows/ApprovalWorkflow.md) - this handler never decides approval itself.
/// The resulting WorkflowInstanceId is attached to the request so InvoiceRequestWorkflowOutcomeHandler
/// can later match the Workflow module's ApprovalOutcomeAnnounced notification back to this document -
/// the same pattern Quotation/SalesReturn established.
/// </summary>
public sealed class SubmitInvoiceRequestCommandHandler(
    InvoiceRequestRepository invoiceRequestRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitInvoiceRequestCommand>
{
    private const string DocumentType = "InvoiceRequestApproval";
    private const string TargetModule = "Sales.InvoiceRequest";

    public async Task Handle(SubmitInvoiceRequestCommand request, CancellationToken cancellationToken)
    {
        var invoiceRequest = await invoiceRequestRepository.GetByIdAsync(request.InvoiceRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("InvoiceRequest", request.InvoiceRequestId);

        invoiceRequest.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, invoiceRequest.Id.ToString(), cancellationToken);
        invoiceRequest.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        invoiceRequestRepository.Update(invoiceRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
