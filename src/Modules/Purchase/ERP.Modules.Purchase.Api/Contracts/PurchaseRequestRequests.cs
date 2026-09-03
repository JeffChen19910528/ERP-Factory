using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.Modules.Purchase.Domain.PurchaseRequests;

namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreatePurchaseRequestRequest(
    string Code,
    Guid DepartmentId,
    PurchaseRequestPriority Priority,
    DateOnly RequiredDate,
    string? CostCenter,
    string? BudgetReference,
    string? Remark,
    IReadOnlyCollection<PurchaseRequestLineInput> Lines);
