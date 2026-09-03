using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierInvoice;

public sealed record SubmitSupplierInvoiceCommand(Guid SupplierInvoiceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierInvoice";
    public string Action => "Submit";
    public string? EntityId => SupplierInvoiceId.ToString();
}

public sealed class SubmitSupplierInvoiceCommandValidator : AbstractValidator<SubmitSupplierInvoiceCommand>
{
    public SubmitSupplierInvoiceCommandValidator() => RuleFor(x => x.SupplierInvoiceId).NotEmpty();
}

/// <summary>Runs Three-Way Matching, records the outcome, then starts a Workflow approval instance -
/// mirrors SubmitVoucherCommandHandler exactly, reusing Finance's own pre-existing IWorkflowService (built
/// in the Voucher sprint) unchanged (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule
/// 4).</summary>
public sealed class SubmitSupplierInvoiceCommandHandler(
    ISupplierInvoiceRepository invoiceRepository, ThreeWayMatchingService matchingService, IWorkflowService workflowService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<SubmitSupplierInvoiceCommand>
{
    private const string DocumentType = "SupplierInvoiceApproval";
    private const string TargetModule = "Finance.SupplierInvoice";

    public async Task Handle(SubmitSupplierInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.SupplierInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierInvoice", request.SupplierInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);

        var matchStatus = await matchingService.MatchAsync(
            invoice.PurchaseOrderId, invoice.GoodsReceiptId, invoice.SupplierId, invoice.TotalAmount, cancellationToken);
        invoice.RecordMatchResult(matchStatus, currentUser.UserId);

        invoice.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, invoice.Id.ToString(), cancellationToken);
        invoice.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
