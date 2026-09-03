using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.CancelSupplierInvoice;

public sealed record CancelSupplierInvoiceCommand(Guid SupplierInvoiceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierInvoice";
    public string Action => "Cancel";
    public string? EntityId => SupplierInvoiceId.ToString();
}

public sealed class CancelSupplierInvoiceCommandValidator : AbstractValidator<CancelSupplierInvoiceCommand>
{
    public CancelSupplierInvoiceCommandValidator() => RuleFor(x => x.SupplierInvoiceId).NotEmpty();
}

public sealed class CancelSupplierInvoiceCommandHandler(
    ISupplierInvoiceRepository invoiceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelSupplierInvoiceCommand>
{
    public async Task Handle(CancelSupplierInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.SupplierInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierInvoice", request.SupplierInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);
        invoice.Cancel(currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
