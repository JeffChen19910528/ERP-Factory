using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using ERP.Modules.Sales.Application.InvoiceRequests.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using InvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Queries.GetInvoiceRequestById;

public sealed record GetInvoiceRequestByIdQuery(Guid InvoiceRequestId) : IQuery<InvoiceRequestDto>;

public sealed class GetInvoiceRequestByIdQueryHandler(InvoiceRequestRepository invoiceRequestRepository)
    : IRequestHandler<GetInvoiceRequestByIdQuery, InvoiceRequestDto>
{
    public async Task<InvoiceRequestDto> Handle(GetInvoiceRequestByIdQuery request, CancellationToken cancellationToken)
    {
        var invoiceRequest = await invoiceRequestRepository.GetByIdAsync(request.InvoiceRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("InvoiceRequest", request.InvoiceRequestId);

        return invoiceRequest.ToDto();
    }
}
