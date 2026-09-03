using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Customer.Application.Customers.Dtos;
using ERP.Modules.Customer.Application.Customers.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Queries.GetCustomerById;

public sealed record GetCustomerByIdQuery(Guid CustomerId) : IQuery<CustomerDto>;

public sealed class GetCustomerByIdQueryHandler(CustomerRepository customerRepository)
    : IRequestHandler<GetCustomerByIdQuery, CustomerDto>
{
    public async Task<CustomerDto> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        return customer.ToDto();
    }
}
