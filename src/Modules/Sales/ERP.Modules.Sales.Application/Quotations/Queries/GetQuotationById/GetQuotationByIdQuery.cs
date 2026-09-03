using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Quotations.Dtos;
using ERP.Modules.Sales.Application.Quotations.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;

namespace ERP.Modules.Sales.Application.Quotations.Queries.GetQuotationById;

public sealed record GetQuotationByIdQuery(Guid QuotationId) : IQuery<QuotationDto>;

public sealed class GetQuotationByIdQueryHandler(QuotationRepository quotationRepository)
    : IRequestHandler<GetQuotationByIdQuery, QuotationDto>
{
    public async Task<QuotationDto> Handle(GetQuotationByIdQuery request, CancellationToken cancellationToken)
    {
        var quotation = await quotationRepository.GetByIdAsync(request.QuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("Quotation", request.QuotationId);

        return quotation.ToDto();
    }
}
