using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using PurchaseRequestEntity = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Mapping;

public static class PurchaseRequestMapping
{
    public static PurchaseRequestDto ToDto(this PurchaseRequestEntity request) => new(
        request.Id,
        request.Code,
        request.DepartmentId,
        request.RequestedBy,
        request.RequestedByName,
        request.Priority.ToString(),
        request.RequiredDate,
        request.CostCenter,
        request.BudgetReference,
        request.Remark,
        request.Status.ToString(),
        request.WorkflowInstanceId,
        request.Lines.Select(l => new PurchaseRequestLineDto(l.Id, l.ProductId, l.Description, l.Quantity, l.WarehouseId, l.Remark)).ToArray());
}
