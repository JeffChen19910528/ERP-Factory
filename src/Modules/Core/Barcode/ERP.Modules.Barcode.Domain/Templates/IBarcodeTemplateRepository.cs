namespace ERP.Modules.Barcode.Domain.Templates;

public interface IBarcodeTemplateRepository
{
    Task<BarcodeTemplate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(BarcodeTemplate template);

    void Update(BarcodeTemplate template);
}
