using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using InvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Commands.CancelInvoiceRequest;

public sealed record CancelInvoiceRequestCommand(Guid InvoiceRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "InvoiceRequest";
    public string Action => "Cancel";
    public string? EntityId => InvoiceRequestId.ToString();
}

public sealed class CancelInvoiceRequestCommandValidator : AbstractValidator<CancelInvoiceRequestCommand>
{
    public CancelInvoiceRequestCommandValidator() => RuleFor(x => x.InvoiceRequestId).NotEmpty();
}

public sealed class CancelInvoiceRequestCommandHandler(
    InvoiceRequestRepository invoiceRequestRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelInvoiceRequestCommand>
{
    public async Task Handle(CancelInvoiceRequestCommand request, CancellationToken cancellationToken)
    {
        var invoiceRequest = await invoiceRequestRepository.GetByIdAsync(request.InvoiceRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("InvoiceRequest", request.InvoiceRequestId);

        invoiceRequest.Cancel(currentUser.UserId);
        invoiceRequestRepository.Update(invoiceRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
