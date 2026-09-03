namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateCashReconciliationRequest(Guid CashAccountId, DateOnly StatementDate, decimal StatementBalance);

public sealed record CloseCashPeriodRequest(Guid CashAccountId, Guid FiscalPeriodId);
