namespace ERP.Modules.Inventory.Api.Contracts;

/// <summary>Method is a string here (Fifo/Average/Standard), parsed by the controller into
/// CostingMethod - Contracts never reference a Domain type directly, mirroring every other request in this
/// module.</summary>
public sealed record CreateCostingPolicyRequest(Guid ProductId, Guid WarehouseId, string Method, decimal? StandardCost, Guid? CurrencyId = null);

public sealed record ChangeCostingMethodRequest(string Method, decimal? StandardCost);

public sealed record UpdateStandardCostRequest(decimal StandardCost);

public sealed record CreateCostAdjustmentRequest(
    Guid ProductId, Guid WarehouseId, decimal Amount, string Reason, DateTimeOffset AdjustedAt, Guid? CurrencyId = null);
