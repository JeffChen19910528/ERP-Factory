using Microsoft.EntityFrameworkCore;
using ISalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesOrderEntity = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class SalesOrderRepository(SalesDbContext dbContext) : EfRepository<SalesOrderEntity, Guid>(dbContext), ISalesOrderRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.SalesOrders.AnyAsync(o => o.CompanyId == companyId && o.Code == code, cancellationToken);

    /// <summary>IgnoreQueryFilters() is required here - Close() soft-deletes an order (MarkDeleted), and
    /// the default query filter would otherwise exclude Closed orders from the count, causing the
    /// yearly sequence to reuse numbers already issued to a now-Closed order.</summary>
    public Task<int> CountForYearAsync(Guid companyId, int year, CancellationToken cancellationToken = default) =>
        dbContext.SalesOrders.IgnoreQueryFilters()
            .CountAsync(o => o.CompanyId == companyId && o.Code.StartsWith($"SO-{year}-"), cancellationToken);

}
