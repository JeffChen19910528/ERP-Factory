namespace ERP.Modules.Sales.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Sales Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class SalesPermissions
{
    public const string SalesCommissionCalculationApprove = "Sales.CommissionCalculation.Approve";
    public const string SalesCommissionCalculationRead = "Sales.CommissionCalculation.Read";
    public const string SalesCommissionCalculationReject = "Sales.CommissionCalculation.Reject";
    public const string SalesCommissionCalculationSettle = "Sales.CommissionCalculation.Settle";
    public const string SalesCommissionCalculationVoid = "Sales.CommissionCalculation.Void";
    public const string SalesCommissionPlanActivate = "Sales.CommissionPlan.Activate";
    public const string SalesCommissionPlanArchive = "Sales.CommissionPlan.Archive";
    public const string SalesCommissionPlanCreate = "Sales.CommissionPlan.Create";
    public const string SalesCommissionPlanDeactivate = "Sales.CommissionPlan.Deactivate";
    public const string SalesCommissionPlanRead = "Sales.CommissionPlan.Read";
    public const string SalesCommissionPlanUpdate = "Sales.CommissionPlan.Update";
    public const string SalesCustomerPricingActivate = "Sales.CustomerPricing.Activate";
    public const string SalesCustomerPricingArchive = "Sales.CustomerPricing.Archive";
    public const string SalesCustomerPricingCreate = "Sales.CustomerPricing.Create";
    public const string SalesCustomerPricingDeactivate = "Sales.CustomerPricing.Deactivate";
    public const string SalesCustomerPricingRead = "Sales.CustomerPricing.Read";
    public const string SalesCustomerPricingUpdate = "Sales.CustomerPricing.Update";
    public const string SalesInvoiceRequestCancel = "Sales.InvoiceRequest.Cancel";
    public const string SalesInvoiceRequestCreate = "Sales.InvoiceRequest.Create";
    public const string SalesInvoiceRequestRead = "Sales.InvoiceRequest.Read";
    public const string SalesInvoiceRequestSubmit = "Sales.InvoiceRequest.Submit";
    public const string SalesOrderApprove = "Sales.Order.Approve";
    public const string SalesOrderCreate = "Sales.Order.Create";
    public const string SalesOrderOverride = "Sales.Order.Override";
    public const string SalesOrderRead = "Sales.Order.Read";
    public const string SalesOrderReject = "Sales.Order.Reject";
    public const string SalesOrderSubmit = "Sales.Order.Submit";
    public const string SalesOrderUpdate = "Sales.Order.Update";
    public const string SalesPromotionActivate = "Sales.Promotion.Activate";
    public const string SalesPromotionArchive = "Sales.Promotion.Archive";
    public const string SalesPromotionCreate = "Sales.Promotion.Create";
    public const string SalesPromotionDeactivate = "Sales.Promotion.Deactivate";
    public const string SalesPromotionRead = "Sales.Promotion.Read";
    public const string SalesPromotionUpdate = "Sales.Promotion.Update";
    public const string SalesQuotationCreate = "Sales.Quotation.Create";
    public const string SalesQuotationRead = "Sales.Quotation.Read";
    public const string SalesQuotationUpdate = "Sales.Quotation.Update";
    public const string SalesReturnCreate = "Sales.Return.Create";
    public const string SalesReturnRead = "Sales.Return.Read";
    public const string SalesReturnSubmit = "Sales.Return.Submit";
    public const string SalesReturnUpdate = "Sales.Return.Update";
    public const string SalesShipmentCancel = "Sales.Shipment.Cancel";
    public const string SalesShipmentConfirm = "Sales.Shipment.Confirm";
    public const string SalesShipmentCreate = "Sales.Shipment.Create";
    public const string SalesShipmentDeliver = "Sales.Shipment.Deliver";
    public const string SalesShipmentRead = "Sales.Shipment.Read";
    public const string SalesShipmentUpdate = "Sales.Shipment.Update";
    public const string SalesShipmentRequestCreate = "Sales.ShipmentRequest.Create";
    public const string SalesShipmentRequestRead = "Sales.ShipmentRequest.Read";
    public const string SalesShipmentRequestUpdate = "Sales.ShipmentRequest.Update";
}
