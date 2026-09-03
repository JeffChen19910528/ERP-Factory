using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;

namespace ERP.Modules.Sales.Application.Quotations.Commands.SubmitQuotation;

public sealed record SubmitQuotationCommand(Guid QuotationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Quotation";
    public string Action => "Submit";
    public string? EntityId => QuotationId.ToString();
}

public sealed class SubmitQuotationCommandValidator : AbstractValidator<SubmitQuotationCommand>
{
    public SubmitQuotationCommandValidator() => RuleFor(x => x.QuotationId).NotEmpty();
}

/// <summary>
/// Submitting a Quotation starts an approval instance in the Workflow module
/// (docs/specifications/workflows/ApprovalWorkflow.md) - this handler never decides approval itself.
/// The resulting WorkflowInstanceId is attached to the Quotation so QuotationWorkflowOutcomeHandler
/// can later match the Workflow module's ApprovalOutcomeAnnounced notification back to this document.
/// </summary>
public sealed class SubmitQuotationCommandHandler(
    QuotationRepository quotationRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitQuotationCommand>
{
    private const string DocumentType = "QuotationApproval";
    private const string TargetModule = "Sales.Quotation";

    public async Task Handle(SubmitQuotationCommand request, CancellationToken cancellationToken)
    {
        var quotation = await quotationRepository.GetByIdAsync(request.QuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("Quotation", request.QuotationId);

        quotation.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, quotation.Id.ToString(), cancellationToken);
        quotation.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        quotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
