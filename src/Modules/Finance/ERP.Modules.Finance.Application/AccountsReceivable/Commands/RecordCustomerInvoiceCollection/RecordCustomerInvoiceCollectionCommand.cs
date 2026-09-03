using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.RecordCustomerInvoiceCollection;

/// <summary>Tracks ReceivedAmount/CollectionStatus, then creates and Posts a Cash Receipt through
/// CashTransactionAutoPostingService - "AR Collection creates Cash Receipt" (docs/specifications/usecases/
/// finance/CashManagement.md, Integration; this closes the deferred Integration Point recorded in
/// AccountsReceivable.md's own Business Rule 6). The Cash Receipt debits the chosen Cash Account's own
/// LinkedGlAccountId and credits the Customer Invoice's own ReceivableAccountId (reduces the asset) - posts
/// immediately, skipping Cash's own Submit/Workflow approval, since the Customer Invoice's own approval
/// already authorized this collection.</summary>
public sealed record RecordCustomerInvoiceCollectionCommand(Guid CustomerInvoiceId, decimal Amount, Guid CashAccountId, DateOnly CollectionDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerInvoice";
    public string Action => "RecordCollection";
    public string? EntityId => CustomerInvoiceId.ToString();
}

public sealed class RecordCustomerInvoiceCollectionCommandValidator : AbstractValidator<RecordCustomerInvoiceCollectionCommand>
{
    public RecordCustomerInvoiceCollectionCommandValidator()
    {
        RuleFor(x => x.CustomerInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.CashAccountId).NotEmpty();
    }
}

public sealed class RecordCustomerInvoiceCollectionCommandHandler(
    ICustomerInvoiceRepository invoiceRepository, CashTransactionAutoPostingService cashPostingService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RecordCustomerInvoiceCollectionCommand>
{
    public async Task Handle(RecordCustomerInvoiceCollectionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.CustomerInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerInvoice", request.CustomerInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);
        invoice.RecordCollection(request.Amount, currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var transactionNumber = $"RCPT-{invoice.InvoiceNumber}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        await cashPostingService.PostAsync(
            currentUser.TenantId, companyId, transactionNumber, request.CashAccountId, CashTransactionType.Receipt, request.Amount,
            request.CollectionDate, invoice.FiscalPeriodId, $"Collection for Customer Invoice {invoice.InvoiceNumber}", invoice.ReceivableAccountId,
            "Finance.CustomerInvoice", invoice.Id, currentUser.UserId, cancellationToken);
    }
}
