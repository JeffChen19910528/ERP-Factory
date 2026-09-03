namespace ERP.Modules.Tax.Domain.TaxProfiles;

/// <summary>Per knowledge/finance/accounting-principles.md "Tax" section.</summary>
public enum TaxType
{
    Vat = 1,
    Gst = 2,
    SalesTax = 3,
    WithholdingTax = 4,
    ImportTax = 5,
    ExportTax = 6
}
