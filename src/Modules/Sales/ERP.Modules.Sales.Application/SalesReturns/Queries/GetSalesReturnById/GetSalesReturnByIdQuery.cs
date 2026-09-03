using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using ERP.Modules.Sales.Application.SalesReturns.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnById;

public sealed record GetSalesReturnByIdQuery(Guid SalesReturnId) : IQuery<SalesReturnDto>;

public sealed class GetSalesReturnByIdQueryHandler(SalesReturnRepository salesReturnRepository)
    : IRequestHandler<GetSalesReturnByIdQuery, SalesReturnDto>
{
    public async Task<SalesReturnDto> Handle(GetSalesReturnByIdQuery request, CancellationToken cancellationToken)
    {
        var salesReturn = await salesReturnRepository.GetByIdAsync(request.SalesReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesReturn", request.SalesReturnId);

        return salesReturn.ToDto();
    }
}
