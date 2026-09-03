namespace ERP.Modules.ImportExport.Application.Providers;

/// <summary>Resolves registered IImportableEntityProvider implementations by EntityKey, exactly mirroring Reporting Engine's IReportDataProviderRegistry.</summary>
public interface IImportableEntityProviderRegistry
{
    IImportableEntityProvider? Find(string entityKey);

    IImportableEntityProvider Get(string entityKey);

    IReadOnlyCollection<IImportableEntityProvider> GetAll();
}

public sealed class ImportableEntityProviderRegistry(IEnumerable<IImportableEntityProvider> providers) : IImportableEntityProviderRegistry
{
    public IImportableEntityProvider? Find(string entityKey) =>
        providers.FirstOrDefault(p => string.Equals(p.EntityKey, entityKey, StringComparison.OrdinalIgnoreCase));

    public IImportableEntityProvider Get(string entityKey) =>
        Find(entityKey) ?? throw new InvalidOperationException($"No IImportableEntityProvider is registered for entity key '{entityKey}'.");

    public IReadOnlyCollection<IImportableEntityProvider> GetAll() => providers.ToList();
}
