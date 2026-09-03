using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierInvoice;

public sealed record CreateSupplierInvoiceCommand(
    string InvoiceNumber, Guid SupplierId, Guid? PurchaseOrderId, Guid? GoodsReceiptId, Guid PayableAccountId, Guid FiscalPeriodId,
    DateOnly InvoiceDate, DateOnly DueDate, string Description, IReadOnlyList<SupplierInvoiceLineRequest> Lines)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierInvoice";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSupplierInvoiceCommandValidator : AbstractValidator<CreateSupplierInvoiceCommand>
{
    public CreateSupplierInvoiceCommandValidator()
    {
        RuleFor(x => x.InvoiceNumber).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.PayableAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.DueDate).GreaterThanOrEqualTo(x => x.InvoiceDate);
        RuleFor(x => x.Lines).Must(l => l.Count >= 1).WithMessage("A Supplier Invoice requires at least 1 Line.");
    }
}

public sealed class CreateSupplierInvoiceCommandHandler(
    ISupplierInvoiceRepository invoiceRepository, IFiscalYearRepository fiscalYearRepository, IAccountRepository accountRepository,
    ISupplierValidationService supplierValidationService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateSupplierInvoiceCommand, Guid>
{
    public async Task<Guid> Handle(CreateSupplierInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Supplier Invoice.");

        if (await invoiceRepository.ExistsWithNumberInCompanyAsync(companyId, request.InvoiceNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "SUPPLIER_INVOICE_NUMBER_ALREADY_EXISTS", $"Invoice Number '{request.InvoiceNumber}' already exists in this Company.");
        }

        var supplier = await supplierValidationService.GetAsync(request.SupplierId, cancellationToken);
        if (!supplier.Exists)
        {
            throw new DomainException("SUPPLIER_NOT_FOUND", "The referenced Supplier does not exist.");
        }

        if (!supplier.IsActive)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOT_ACTIVE", "Supplier must be Active.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        await AccountsPayableAccountValidation.ValidateAccountAsync(accountRepository, companyId, request.PayableAccountId, cancellationToken);

        var lineInputs = await AccountsPayableAccountValidation.ValidateAndBuildInvoiceLinesAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var invoice = SupplierInvoiceAggregate.Create(
            currentUser.TenantId, companyId, request.InvoiceNumber, request.SupplierId, request.PurchaseOrderId, request.GoodsReceiptId,
            request.PayableAccountId, request.FiscalPeriodId, request.InvoiceDate, request.DueDate, request.Description, lineInputs,
            currentUser.UserId);

        invoiceRepository.Add(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return invoice.Id;
    }
}
