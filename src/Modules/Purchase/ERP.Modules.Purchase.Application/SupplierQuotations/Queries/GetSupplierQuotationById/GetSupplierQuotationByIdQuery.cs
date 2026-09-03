using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;
using ERP.Modules.Purchase.Application.SupplierQuotations.Mapping;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Queries.GetSupplierQuotationById;

public sealed record GetSupplierQuotationByIdQuery(Guid SupplierQuotationId) : IQuery<SupplierQuotationDto>;

/// <summary>Verifies Company ownership before returning the record - see SupplierQuotationCompanyGuard's
/// own doc comment (mirrors GetRfqByIdQueryHandler's own fix).</summary>
public sealed class GetSupplierQuotationByIdQueryHandler(ISupplierQuotationRepository supplierQuotationRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetSupplierQuotationByIdQuery, SupplierQuotationDto>
{
    public async Task<SupplierQuotationDto> Handle(GetSupplierQuotationByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var quotation = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        quotation.EnsureBelongsToCompany(companyId);

        return quotation.ToDto();
    }
}
