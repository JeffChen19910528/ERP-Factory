namespace ERP.Modules.Reporting.Application.Providers;

/// <summary>
/// Resolves registered IReportDataProvider implementations by ProviderKey. DI-backed: every provider any
/// module registers via `services.AddScoped&lt;IReportDataProvider, TProvider&gt;()` (or singleton) is
/// discovered automatically here - the registry does not hardcode any provider, including its own
/// AuditLogReportDataProvider.
/// </summary>
public interface IReportDataProviderRegistry
{
    IReportDataProvider? Find(string providerKey);

    IReportDataProvider Get(string providerKey);

    IReadOnlyCollection<IReportDataProvider> GetAll();
}

public sealed class ReportDataProviderRegistry(IEnumerable<IReportDataProvider> providers) : IReportDataProviderRegistry
{
    public IReportDataProvider? Find(string providerKey) =>
        providers.FirstOrDefault(p => string.Equals(p.ProviderKey, providerKey, StringComparison.OrdinalIgnoreCase));

    public IReportDataProvider Get(string providerKey) =>
        Find(providerKey) ?? throw new InvalidOperationException($"No IReportDataProvider is registered for provider key '{providerKey}'.");

    public IReadOnlyCollection<IReportDataProvider> GetAll() => providers.ToList();
}
