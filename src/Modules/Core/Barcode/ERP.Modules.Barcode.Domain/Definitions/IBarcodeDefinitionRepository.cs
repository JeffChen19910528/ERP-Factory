namespace ERP.Modules.Barcode.Domain.Definitions;

public interface IBarcodeDefinitionRepository
{
    Task<BarcodeDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BarcodeDefinition?> GetDefaultByEntityTypeAsync(Guid companyId, string entityType, CancellationToken cancellationToken = default);

    Task<bool> ExistsDefaultForEntityTypeAsync(Guid companyId, string entityType, Guid? excludeId = null, CancellationToken cancellationToken = default);

    Task<bool> AnyReferencingTemplateAsync(Guid barcodeTemplateId, CancellationToken cancellationToken = default);

    void Add(BarcodeDefinition definition);

    void Update(BarcodeDefinition definition);
}
