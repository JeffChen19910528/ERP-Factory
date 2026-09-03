using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerStatement;

public sealed record GetCustomerStatementQuery(Guid CompanyId, Guid CustomerId, DateOnly DateFrom, DateOnly DateTo) : IQuery<CustomerStatementDto>;

public interface ICustomerStatementReadStore
{
    Task<CustomerStatementDto> GetAsync(GetCustomerStatementQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetCustomerStatementQueryHandler(ICustomerStatementReadStore readStore)
    : IRequestHandler<GetCustomerStatementQuery, CustomerStatementDto>
{
    public Task<CustomerStatementDto> Handle(GetCustomerStatementQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}
