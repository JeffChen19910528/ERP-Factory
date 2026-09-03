namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Generates the next RFQ Code for a Company. No platform Document Number module exists yet (PRODUCT.md/
/// ROADMAP.md/MODULES.md list one under Phase 1, but PROGRESS.md's actual completed-module checklist never
/// built it, and it is not part of this task's integration list) - per module-boundary-standard.md/
/// MODULES.md's "never invent a new module" rule, RFQ generates its own Code in-module instead. If a real
/// Document Number module is built later, this interface can be re-implemented as an HTTP call to it with
/// zero change to Rfq's own Domain layer, since Rfq.Create only ever receives an already-generated string.
/// </summary>
public interface IRfqNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
