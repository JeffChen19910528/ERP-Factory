using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetSalesOrderApprovalHistory;

/// <summary>Backs the Approval Timeline / Approval History frontend components - a focused view of
/// just the audit trail, separate from GetSalesOrderApprovalStatusQuery's fuller snapshot.</summary>
public sealed record GetSalesOrderApprovalHistoryQuery(Guid SalesOrderId) : IQuery<IReadOnlyCollection<ApprovalHistoryEntryDto>>;

public sealed class GetSalesOrderApprovalHistoryQueryHandler(SalesOrderApprovalRepository salesOrderApprovalRepository)
    : IRequestHandler<GetSalesOrderApprovalHistoryQuery, IReadOnlyCollection<ApprovalHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<ApprovalHistoryEntryDto>> Handle(GetSalesOrderApprovalHistoryQuery request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        return approval.History.OrderBy(h => h.DecidedAt)
            .Select(h => new ApprovalHistoryEntryDto(h.Id, h.StepNumber, h.ApproverId, h.Decision.ToString(), h.Reason, h.DecidedAt, h.PreviousStatus.ToString(), h.NewStatus.ToString()))
            .ToArray();
    }
}
