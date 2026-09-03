using ERP.Modules.Sales.Application.Common.Ports;
using ISalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Infrastructure.Persistence;

/// <summary>
/// Format `SO-{YYYY}-{000000}` per docs/metadata/document-types/sales-order.metadata.md's Number
/// Sequence (reset yearly). Count-then-increment against the `sales` schema itself - there is no
/// shared platform-wide NumberSequence module (see ISalesOrderNumberService's doc comment). This is
/// not safe under concurrent order creation within the same company/year (a classic
/// count-then-insert race) without a real DB sequence or a retry-on-unique-constraint-violation loop;
/// `CodeExistsAsync`'s unique index will at least reject a collision rather than silently overwrite,
/// but the caller currently does not retry - documented as a known limitation in the module README.
/// </summary>
public sealed class SalesOrderNumberService(ISalesOrderRepository salesOrderRepository) : ISalesOrderNumberService
{
    public async Task<string> NextAsync(Guid companyId, DateOnly orderDate, CancellationToken cancellationToken = default)
    {
        var year = orderDate.Year;
        var count = await salesOrderRepository.CountForYearAsync(companyId, year, cancellationToken);
        return $"SO-{year}-{count + 1:D6}";
    }
}
