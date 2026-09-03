using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrders;

public interface ISalesOrderRepository : IRepository<SalesOrder, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    /// <summary>Backs ISalesOrderNumberService - counts existing orders for the company/year to derive
    /// the next sequence number (see the module README's documented limitation on concurrency).</summary>
    Task<int> CountForYearAsync(Guid companyId, int year, CancellationToken cancellationToken = default);
}
