using ERP.Modules.Sales.Application.CommissionPlans.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateCommissionPlanRequest(
    string Code,
    string Name,
    Guid? SalespersonId,
    string? SalespersonCategory,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<CommissionRateTierDto> Tiers);

public sealed record UpdateCommissionPlanRequest(
    string Name,
    Guid? SalespersonId,
    string? SalespersonCategory,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<CommissionRateTierDto> Tiers);
