using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Mapping;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.GetSupplierInvoiceById;

public sealed record GetSupplierInvoiceByIdQuery(Guid Id) : IQuery<SupplierInvoiceDto>;

public sealed class GetSupplierInvoiceByIdQueryHandler(ISupplierInvoiceRepository invoiceRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetSupplierInvoiceByIdQuery, SupplierInvoiceDto>
{
    public async Task<SupplierInvoiceDto> Handle(GetSupplierInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var invoice = await invoiceRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierInvoice", request.Id);

        invoice.EnsureBelongsToCompany(companyId);

        return invoice.ToDto();
    }
}
