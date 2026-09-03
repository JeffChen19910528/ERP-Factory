namespace ERP.Modules.Sales.Api.Contracts;

public sealed record ApproveSalesOrderRequest(int? StepNumber, string? Comment);

public sealed record RejectSalesOrderRequest(int? StepNumber, string Reason);

public sealed record DelegateApprovalStepRequest(int? StepNumber, Guid ToApproverId);

public sealed record EscalateApprovalStepRequest(int? StepNumber, string? Reason);

public sealed record OverrideSalesOrderApprovalRequest(bool Approved, string Reason);
