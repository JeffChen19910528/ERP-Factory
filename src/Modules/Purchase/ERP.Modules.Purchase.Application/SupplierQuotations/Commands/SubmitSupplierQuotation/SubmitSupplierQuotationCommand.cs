using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Commands.SubmitSupplierQuotation;

public sealed record SubmitSupplierQuotationCommand(Guid SupplierQuotationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "SupplierQuotation";
    public string Action => "Submit";
    public string? EntityId => SupplierQuotationId.ToString();
}

public sealed class SubmitSupplierQuotationCommandValidator : AbstractValidator<SubmitSupplierQuotationCommand>
{
    public SubmitSupplierQuotationCommandValidator() => RuleFor(x => x.SupplierQuotationId).NotEmpty();
}

/// <summary>
/// Submitting a Supplier Quotation starts an approval instance in the Workflow module - this handler never
/// decides Accept/Reject itself, mirroring SubmitPurchaseRequestCommandHandler exactly.
/// </summary>
public sealed class SubmitSupplierQuotationCommandHandler(
    ISupplierQuotationRepository supplierQuotationRepository,
    IWorkflowService workflowService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitSupplierQuotationCommand>
{
    private const string DocumentType = "SupplierQuotationApproval";
    private const string TargetModule = "Purchase.SupplierQuotation";

    public async Task Handle(SubmitSupplierQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var quotation = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        quotation.EnsureBelongsToCompany(companyId);
        quotation.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        quotation.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, quotation.Id.ToString(), cancellationToken);
        quotation.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        supplierQuotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
