namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

/// <summary>
/// Output of IApprovalChainResolver (Application layer) - the resolved, ordered set of steps for one
/// Sales Order's approval. `Level` groups steps that approve in parallel (docs/rules "Parallel Approval
/// Support"): every step sharing the same Level must be Approved before the chain advances to the next
/// Level; a Rejected decision at any step immediately rejects the whole chain. `ApproverRole` is a
/// configurable role code (e.g. "SalesManager", "Finance", "CFO") - never a hardcoded enum, per
/// CLAUDE.md's Permission Rules ("Never hardcode roles").
/// </summary>
public sealed record ApprovalStepDefinition(int Level, string ApproverRole);
