namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// "Order Number generated automatically" (docs/specifications/usecases/sales/CreateSalesOrder.md).
/// Matches docs/metadata/document-types/sales-order.metadata.md's Number Sequence (format
/// `SO-{YYYY}-{000000}`, reset yearly). Implemented in Infrastructure against the Sales schema itself -
/// there is no shared platform-wide NumberSequence module yet (SalesBlueprint.md lists NumberSequence
/// as a dependency, but no such module has been built), so this is Sales' own local sequence, not a
/// generic one other modules could reuse. See the module README for the documented limitation.
/// </summary>
public interface ISalesOrderNumberService
{
    Task<string> NextAsync(Guid companyId, DateOnly orderDate, CancellationToken cancellationToken = default);
}
