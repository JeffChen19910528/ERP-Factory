using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetSalesOrderApprovalStatus;

public sealed record GetSalesOrderApprovalStatusQuery(Guid SalesOrderId) : IQuery<SalesOrderApprovalDto>;

public sealed class GetSalesOrderApprovalStatusQueryHandler(SalesOrderApprovalRepository salesOrderApprovalRepository)
    : IRequestHandler<GetSalesOrderApprovalStatusQuery, SalesOrderApprovalDto>
{
    public async Task<SalesOrderApprovalDto> Handle(GetSalesOrderApprovalStatusQuery request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        return approval.ToDto();
    }
}
