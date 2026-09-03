namespace ERP.Modules.Barcode.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Barcode Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class BarcodePermissions
{
    public const string BarcodeDefinitionCreate = "Barcode.Definition.Create";
    public const string BarcodeDefinitionDelete = "Barcode.Definition.Delete";
    public const string BarcodeDefinitionRead = "Barcode.Definition.Read";
    public const string BarcodeDefinitionUpdate = "Barcode.Definition.Update";
    public const string BarcodeGenerate = "Barcode.Generate";
    public const string BarcodeParse = "Barcode.Parse";
    public const string BarcodeTemplateChangeStatus = "Barcode.Template.ChangeStatus";
    public const string BarcodeTemplateCreate = "Barcode.Template.Create";
    public const string BarcodeTemplateDelete = "Barcode.Template.Delete";
    public const string BarcodeTemplateRead = "Barcode.Template.Read";
    public const string BarcodeTemplateUpdate = "Barcode.Template.Update";
    public const string BarcodeValidate = "Barcode.Validate";
}
