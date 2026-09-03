using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.LedgerBalances.Events;

public sealed record LedgerBalanceUpdated(Guid LedgerBalanceId, Guid TenantId, Guid CompanyId, Guid AccountId, Guid FiscalPeriodId, decimal ClosingBalance) : DomainEvent;
