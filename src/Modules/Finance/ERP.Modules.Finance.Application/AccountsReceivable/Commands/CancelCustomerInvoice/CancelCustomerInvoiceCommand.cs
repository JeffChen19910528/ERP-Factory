using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.CancelCustomerInvoice;

public sealed record CancelCustomerInvoiceCommand(Guid CustomerInvoiceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerInvoice";
    public string Action => "Cancel";
    public string? EntityId => CustomerInvoiceId.ToString();
}

public sealed class CancelCustomerInvoiceCommandValidator : AbstractValidator<CancelCustomerInvoiceCommand>
{
    public CancelCustomerInvoiceCommandValidator() => RuleFor(x => x.CustomerInvoiceId).NotEmpty();
}

public sealed class CancelCustomerInvoiceCommandHandler(
    ICustomerInvoiceRepository invoiceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelCustomerInvoiceCommand>
{
    public async Task Handle(CancelCustomerInvoiceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.CustomerInvoiceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerInvoice", request.CustomerInvoiceId);

        invoice.EnsureBelongsToCompany(companyId);
        invoice.Cancel(currentUser.UserId);

        invoiceRepository.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
