namespace ERP.Modules.Sales.Api.Contracts;

public sealed record RejectCommissionCalculationRequest(string Reason);

public sealed record VoidCommissionCalculationRequest(string Reason);
