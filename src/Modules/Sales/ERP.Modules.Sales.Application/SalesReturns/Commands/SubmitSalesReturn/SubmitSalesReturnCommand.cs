using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.Commands.SubmitSalesReturn;

public sealed record SubmitSalesReturnCommand(Guid SalesReturnId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesReturn";
    public string Action => "Submit";
    public string? EntityId => SalesReturnId.ToString();
}

public sealed class SubmitSalesReturnCommandValidator : AbstractValidator<SubmitSalesReturnCommand>
{
    public SubmitSalesReturnCommandValidator() => RuleFor(x => x.SalesReturnId).NotEmpty();
}

/// <summary>
/// Submitting a Sales Return starts an approval instance in the Workflow module
/// (docs/specifications/workflows/ApprovalWorkflow.md) - this handler never decides approval itself.
/// The resulting WorkflowInstanceId is attached to the return so SalesReturnWorkflowOutcomeHandler can
/// later match the Workflow module's ApprovalOutcomeAnnounced notification back to this document -
/// the same pattern Quotation established.
/// </summary>
public sealed class SubmitSalesReturnCommandHandler(
    SalesReturnRepository salesReturnRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitSalesReturnCommand>
{
    private const string DocumentType = "SalesReturnApproval";
    private const string TargetModule = "Sales.SalesReturn";

    public async Task Handle(SubmitSalesReturnCommand request, CancellationToken cancellationToken)
    {
        var salesReturn = await salesReturnRepository.GetByIdAsync(request.SalesReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesReturn", request.SalesReturnId);

        salesReturn.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, salesReturn.Id.ToString(), cancellationToken);
        salesReturn.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        salesReturnRepository.Update(salesReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
