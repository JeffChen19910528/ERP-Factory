namespace ERP.Modules.Purchase.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Purchase Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class PurchasePermissions
{
    public const string PurchaseGoodsReceiptCancel = "Purchase.GoodsReceipt.Cancel";
    public const string PurchaseGoodsReceiptCreate = "Purchase.GoodsReceipt.Create";
    public const string PurchaseGoodsReceiptRead = "Purchase.GoodsReceipt.Read";
    public const string PurchaseGoodsReceiptSubmit = "Purchase.GoodsReceipt.Submit";
    public const string PurchasePurchaseOrderCancel = "Purchase.PurchaseOrder.Cancel";
    public const string PurchasePurchaseOrderCreate = "Purchase.PurchaseOrder.Create";
    public const string PurchasePurchaseOrderRead = "Purchase.PurchaseOrder.Read";
    public const string PurchasePurchaseOrderRevise = "Purchase.PurchaseOrder.Revise";
    public const string PurchasePurchaseOrderSubmit = "Purchase.PurchaseOrder.Submit";
    public const string PurchasePurchaseRequestCancel = "Purchase.PurchaseRequest.Cancel";
    public const string PurchasePurchaseRequestCreate = "Purchase.PurchaseRequest.Create";
    public const string PurchasePurchaseRequestRead = "Purchase.PurchaseRequest.Read";
    public const string PurchasePurchaseRequestSubmit = "Purchase.PurchaseRequest.Submit";
    public const string PurchasePurchaseReturnCancel = "Purchase.PurchaseReturn.Cancel";
    public const string PurchasePurchaseReturnComplete = "Purchase.PurchaseReturn.Complete";
    public const string PurchasePurchaseReturnCreate = "Purchase.PurchaseReturn.Create";
    public const string PurchasePurchaseReturnRead = "Purchase.PurchaseReturn.Read";
    public const string PurchasePurchaseReturnSubmit = "Purchase.PurchaseReturn.Submit";
    public const string PurchaseRfqCancel = "Purchase.Rfq.Cancel";
    public const string PurchaseRfqClose = "Purchase.Rfq.Close";
    public const string PurchaseRfqCreate = "Purchase.Rfq.Create";
    public const string PurchaseRfqInvite = "Purchase.Rfq.Invite";
    public const string PurchaseRfqRead = "Purchase.Rfq.Read";
    public const string PurchaseRfqRevise = "Purchase.Rfq.Revise";
    public const string PurchaseRfqSend = "Purchase.Rfq.Send";
    public const string PurchaseSupplierQuotationCancel = "Purchase.SupplierQuotation.Cancel";
    public const string PurchaseSupplierQuotationCreate = "Purchase.SupplierQuotation.Create";
    public const string PurchaseSupplierQuotationRead = "Purchase.SupplierQuotation.Read";
    public const string PurchaseSupplierQuotationRevise = "Purchase.SupplierQuotation.Revise";
    public const string PurchaseSupplierQuotationSubmit = "Purchase.SupplierQuotation.Submit";
}
