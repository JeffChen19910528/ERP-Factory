using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerInvoice;

public sealed record SubmitCustomerInvoiceCommand(Guid CustomerInvoiceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerInvoice";
    public string Action => "Submit";
    public string? EntityId => CustomerInvoiceId.ToString();
}

public sealed class SubmitCustomerInvoiceCommandValidator : AbstractValidator<SubmitCustomerInvoiceCommand>
{
    public SubmitCustomerInvoiceCommandValidator() => RuleFor(x => x.CustomerInvoiceId).NotEmpty();
}

/// <summary>Runs Invoice Request Matching, records the outcome, then starts a Workflow approval instance -
/// mirrors SubmitSupplierInvoiceCommandHandler exactly, reusing Finance's own pre-existing IWorkflowService
/// (built in the Voucher sprint) unchanged (docs/specifications/usecases/finance/AccountsReceivable.md,
/// Business Rule 4).</summary>
public sealed class SubmitCustomerInvoiceCommandHandler(
    ICustomerInvoiceRepository invoiceRepository, InvoiceRequestMatchingService matchingService, IWorkflowService workflowService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<SubmitCustomerInvoiceCommand>
{
    private const string DocumentType = "CustomerInvoiceApproval";
    private const string TargetModule = "Finance.CustomerInvoice";

    public async Task Handle(SubmitCustomerInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.CustomerInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerInvoice", request.CustomerInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);

        var matchStatus = await matchingService.MatchAsync(invoice.InvoiceRequestId, invoice.CustomerId, invoice.TotalAmount, cancellationToken);
        invoice.RecordMatchResult(matchStatus, currentUser.UserId);

        invoice.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, invoice.Id.ToString(), cancellationToken);
        invoice.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
