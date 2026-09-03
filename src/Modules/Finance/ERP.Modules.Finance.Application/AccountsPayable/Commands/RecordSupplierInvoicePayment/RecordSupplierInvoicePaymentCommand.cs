using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.RecordSupplierInvoicePayment;

/// <summary>Tracks PaidAmount/PaymentStatus, then creates and Posts a Cash Payment through
/// CashTransactionAutoPostingService - "AP Payment creates Cash Payment" (docs/specifications/usecases/
/// finance/CashManagement.md, Integration; this closes the deferred Integration Point recorded in
/// AccountsPayable.md's own Business Rule 6). The Cash Payment credits the Supplier Invoice's own
/// PayableAccountId (reduces the liability) and debits the chosen Cash Account's own LinkedGlAccountId -
/// posts immediately, skipping Cash's own Submit/Workflow approval, since the Supplier Invoice's own
/// approval already authorized this payment.</summary>
public sealed record RecordSupplierInvoicePaymentCommand(Guid SupplierInvoiceId, decimal Amount, Guid CashAccountId, DateOnly PaymentDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierInvoice";
    public string Action => "RecordPayment";
    public string? EntityId => SupplierInvoiceId.ToString();
}

public sealed class RecordSupplierInvoicePaymentCommandValidator : AbstractValidator<RecordSupplierInvoicePaymentCommand>
{
    public RecordSupplierInvoicePaymentCommandValidator()
    {
        RuleFor(x => x.SupplierInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.CashAccountId).NotEmpty();
    }
}

public sealed class RecordSupplierInvoicePaymentCommandHandler(
    ISupplierInvoiceRepository invoiceRepository, CashTransactionAutoPostingService cashPostingService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RecordSupplierInvoicePaymentCommand>
{
    public async Task Handle(RecordSupplierInvoicePaymentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.SupplierInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierInvoice", request.SupplierInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);
        invoice.RecordPayment(request.Amount, currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var transactionNumber = $"PMT-{invoice.InvoiceNumber}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        await cashPostingService.PostAsync(
            currentUser.TenantId, companyId, transactionNumber, request.CashAccountId, CashTransactionType.Payment, request.Amount,
            request.PaymentDate, invoice.FiscalPeriodId, $"Payment for Supplier Invoice {invoice.InvoiceNumber}", invoice.PayableAccountId,
            "Finance.SupplierInvoice", invoice.Id, currentUser.UserId, cancellationToken);
    }
}
