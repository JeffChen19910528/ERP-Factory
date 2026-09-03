using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.GetVendorStatement;

public sealed record GetVendorStatementQuery(Guid CompanyId, Guid SupplierId, DateOnly DateFrom, DateOnly DateTo) : IQuery<VendorStatementDto>;

public interface IVendorStatementReadStore
{
    Task<VendorStatementDto> GetAsync(GetVendorStatementQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetVendorStatementQueryHandler(IVendorStatementReadStore readStore)
    : IRequestHandler<GetVendorStatementQuery, VendorStatementDto>
{
    public Task<VendorStatementDto> Handle(GetVendorStatementQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}
