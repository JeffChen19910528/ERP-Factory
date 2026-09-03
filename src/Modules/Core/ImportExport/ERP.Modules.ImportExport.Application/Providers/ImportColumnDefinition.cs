namespace ERP.Modules.ImportExport.Application.Providers;

public enum ImportColumnDataType
{
    String = 1,
    Integer = 2,
    Decimal = 3,
    Boolean = 4,
    Date = 5
}

/// <summary>One column a provider expects the uploaded file to contain, declared up front so ValidateImportCommand can reject a wrong column schema before running any row-level business validation.</summary>
public sealed record ImportColumnDefinition(string Name, ImportColumnDataType DataType, bool Required);
