namespace ERP.Modules.Finance.Application.Common.Ports;

/// <summary>
/// Resolves a Tax Profile's own effective rate on a given date via the Tax module's public REST API
/// (GetRateAsOf) - a module-local read-only port, the identical shape Sales' own ITaxProfileService already
/// established (module-boundary-standard.md - cross-module reads go over internal HTTP, never a direct
/// project reference to another module's Application layer).
/// </summary>
public interface ITaxProfileService
{
    /// <summary>Null means no Tax Rate is effective for this Tax Profile on this date (the Tax Profile does
    /// not exist, or has no Rate covering AsOfDate) - the caller treats this identically to an explicit
    /// exemption, never as an error.</summary>
    Task<decimal?> GetRateAsOfAsync(Guid taxProfileId, DateOnly asOfDate, CancellationToken cancellationToken = default);
}
