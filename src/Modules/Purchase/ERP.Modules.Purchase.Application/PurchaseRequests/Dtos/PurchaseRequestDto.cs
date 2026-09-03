namespace ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;

public sealed record PurchaseRequestLineInput(Guid ProductId, string? Description, decimal Quantity, Guid WarehouseId, string? Remark);

public sealed record PurchaseRequestLineDto(Guid Id, Guid ProductId, string? Description, decimal Quantity, Guid WarehouseId, string? Remark);

public sealed record PurchaseRequestDto(
    Guid Id,
    string Code,
    Guid DepartmentId,
    Guid RequestedBy,
    string RequestedByName,
    string Priority,
    DateOnly RequiredDate,
    string? CostCenter,
    string? BudgetReference,
    string? Remark,
    string Status,
    Guid? WorkflowInstanceId,
    IReadOnlyCollection<PurchaseRequestLineDto> Lines);
