namespace ERP.Modules.ImportExport.Domain.ImportBatches;

/// <summary>The only two formats this pass parses. PDF/other formats do not make sense as a bulk tabular import source.</summary>
public enum ImportFileFormat
{
    Csv = 1,
    Excel = 2
}
