using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CustomerPrices.Dtos;
using ERP.Modules.Sales.Application.CustomerPrices.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.Application.CustomerPrices.Queries.GetCustomerPriceById;

public sealed record GetCustomerPriceByIdQuery(Guid CustomerPriceId) : IQuery<CustomerPriceDto>;

public sealed class GetCustomerPriceByIdQueryHandler(CustomerPriceRepository customerPriceRepository)
    : IRequestHandler<GetCustomerPriceByIdQuery, CustomerPriceDto>
{
    public async Task<CustomerPriceDto> Handle(GetCustomerPriceByIdQuery request, CancellationToken cancellationToken)
    {
        var customerPrice = await customerPriceRepository.GetByIdAsync(request.CustomerPriceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerPrice", request.CustomerPriceId);

        return customerPrice.ToDto();
    }
}
