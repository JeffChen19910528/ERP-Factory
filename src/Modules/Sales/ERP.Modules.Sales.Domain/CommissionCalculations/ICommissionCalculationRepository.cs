using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CommissionCalculations;

public interface ICommissionCalculationRepository : IRepository<CommissionCalculation, Guid>
{
    /// <summary>Used by SalesOrderClosedCommissionHandler as an idempotency guard - a Sales Order's
    /// SalesOrderClosed domain event must never produce two CommissionCalculation records if the handler
    /// is ever invoked more than once for the same order (e.g. an at-least-once message redelivery).</summary>
    Task<CommissionCalculation?> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default);
}
