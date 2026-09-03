namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>
/// Generates the next Purchase Return Code for a Company. Same in-module numbering decision as every prior
/// Purchase document's own number generator (no Document Number module exists) - a fifth document series,
/// "RET-" (not "PR-", to avoid visual confusion with Purchase Request's own unrelated, differently-sourced
/// Code).
/// </summary>
public interface IPurchaseReturnNumberGenerator
{
    Task<string> NextAsync(Guid companyId, CancellationToken cancellationToken = default);
}
