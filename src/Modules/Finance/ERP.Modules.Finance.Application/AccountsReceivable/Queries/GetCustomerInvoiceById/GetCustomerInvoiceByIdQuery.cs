using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Mapping;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerInvoiceById;

public sealed record GetCustomerInvoiceByIdQuery(Guid Id) : IQuery<CustomerInvoiceDto>;

public sealed class GetCustomerInvoiceByIdQueryHandler(ICustomerInvoiceRepository invoiceRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCustomerInvoiceByIdQuery, CustomerInvoiceDto>
{
    public async Task<CustomerInvoiceDto> Handle(GetCustomerInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerInvoice", request.Id);

        invoice.EnsureBelongsToCompany(companyId);

        return invoice.ToDto();
    }
}
