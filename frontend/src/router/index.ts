import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth'
import DefaultLayout from '../layouts/DefaultLayout.vue'
import LoginView from '../views/LoginView.vue'
import QuotationListView from '../modules/sales/quotations/views/QuotationListView.vue'
import QuotationCreateView from '../modules/sales/quotations/views/QuotationCreateView.vue'
import QuotationDetailView from '../modules/sales/quotations/views/QuotationDetailView.vue'
import SalesOrderListView from '../modules/sales/sales-orders/views/SalesOrderListView.vue'
import SalesOrderCreateView from '../modules/sales/sales-orders/views/SalesOrderCreateView.vue'
import SalesOrderDetailView from '../modules/sales/sales-orders/views/SalesOrderDetailView.vue'
import SalesOrderEditView from '../modules/sales/sales-orders/views/SalesOrderEditView.vue'
import ApprovalInboxView from '../modules/sales/approvals/views/ApprovalInboxView.vue'
import ApprovalDetailView from '../modules/sales/approvals/views/ApprovalDetailView.vue'
import ApprovalDashboardView from '../modules/sales/approvals/views/ApprovalDashboardView.vue'
import ReservationListView from '../modules/inventory/reservations/views/ReservationListView.vue'
import ReservationDetailView from '../modules/inventory/reservations/views/ReservationDetailView.vue'
import ReservationDashboardView from '../modules/inventory/reservations/views/ReservationDashboardView.vue'
import ShipmentListView from '../modules/sales/shipments/views/ShipmentListView.vue'
import ShipmentCreateView from '../modules/sales/shipments/views/ShipmentCreateView.vue'
import ShipmentDetailView from '../modules/sales/shipments/views/ShipmentDetailView.vue'
import ShipmentDashboardView from '../modules/sales/shipments/views/ShipmentDashboardView.vue'
import SalesReturnListView from '../modules/sales/sales-returns/views/SalesReturnListView.vue'
import SalesReturnCreateView from '../modules/sales/sales-returns/views/SalesReturnCreateView.vue'
import SalesReturnDetailView from '../modules/sales/sales-returns/views/SalesReturnDetailView.vue'
import SalesReturnDashboardView from '../modules/sales/sales-returns/views/SalesReturnDashboardView.vue'
import InvoiceRequestListView from '../modules/sales/invoice-requests/views/InvoiceRequestListView.vue'
import InvoiceRequestCreateView from '../modules/sales/invoice-requests/views/InvoiceRequestCreateView.vue'
import InvoiceRequestDetailView from '../modules/sales/invoice-requests/views/InvoiceRequestDetailView.vue'
import CustomerPriceListView from '../modules/sales/customer-pricing/views/CustomerPriceListView.vue'
import CustomerPriceCreateView from '../modules/sales/customer-pricing/views/CustomerPriceCreateView.vue'
import CustomerPriceDetailView from '../modules/sales/customer-pricing/views/CustomerPriceDetailView.vue'
import PromotionListView from '../modules/sales/promotions/views/PromotionListView.vue'
import PromotionCreateView from '../modules/sales/promotions/views/PromotionCreateView.vue'
import PromotionDetailView from '../modules/sales/promotions/views/PromotionDetailView.vue'
import CommissionPlanListView from '../modules/sales/commission-plans/views/CommissionPlanListView.vue'
import CommissionPlanCreateView from '../modules/sales/commission-plans/views/CommissionPlanCreateView.vue'
import CommissionPlanDetailView from '../modules/sales/commission-plans/views/CommissionPlanDetailView.vue'
import CommissionCalculationListView from '../modules/sales/commission-calculations/views/CommissionCalculationListView.vue'
import CommissionCalculationDetailView from '../modules/sales/commission-calculations/views/CommissionCalculationDetailView.vue'
import ReportDefinitionListView from '../modules/core/reporting/report-definitions/views/ReportDefinitionListView.vue'
import ReportDefinitionCreateView from '../modules/core/reporting/report-definitions/views/ReportDefinitionCreateView.vue'
import ReportDefinitionDetailView from '../modules/core/reporting/report-definitions/views/ReportDefinitionDetailView.vue'
import ReportExecutionListView from '../modules/core/reporting/report-executions/views/ReportExecutionListView.vue'
import ReportScheduleListView from '../modules/core/reporting/report-schedules/views/ReportScheduleListView.vue'
import ReportScheduleCreateView from '../modules/core/reporting/report-schedules/views/ReportScheduleCreateView.vue'
import DashboardDefinitionListView from '../modules/core/dashboard/dashboard-definitions/views/DashboardDefinitionListView.vue'
import DashboardDefinitionCreateView from '../modules/core/dashboard/dashboard-definitions/views/DashboardDefinitionCreateView.vue'
import DashboardDefinitionDetailView from '../modules/core/dashboard/dashboard-definitions/views/DashboardDefinitionDetailView.vue'
import ImportWizardView from '../modules/core/import-export/imports/views/ImportWizardView.vue'
import ExportRunView from '../modules/core/import-export/exports/views/ExportRunView.vue'
import BarcodeTemplateListView from '../modules/core/barcode/templates/views/BarcodeTemplateListView.vue'
import BarcodeDefinitionListView from '../modules/core/barcode/definitions/views/BarcodeDefinitionListView.vue'
import BarcodeOperationsView from '../modules/core/barcode/operations/views/BarcodeOperationsView.vue'
import RfDeviceListView from '../modules/core/rf-device/devices/views/RfDeviceListView.vue'
import PurchaseRequestListView from '../modules/purchase/purchase-requests/views/PurchaseRequestListView.vue'
import PurchaseRequestCreateView from '../modules/purchase/purchase-requests/views/PurchaseRequestCreateView.vue'
import PurchaseRequestDetailView from '../modules/purchase/purchase-requests/views/PurchaseRequestDetailView.vue'
import RfqListView from '../modules/purchase/rfqs/views/RfqListView.vue'
import RfqCreateView from '../modules/purchase/rfqs/views/RfqCreateView.vue'
import RfqDetailView from '../modules/purchase/rfqs/views/RfqDetailView.vue'
import SupplierQuotationListView from '../modules/purchase/supplier-quotations/views/SupplierQuotationListView.vue'
import SupplierQuotationCreateView from '../modules/purchase/supplier-quotations/views/SupplierQuotationCreateView.vue'
import SupplierQuotationDetailView from '../modules/purchase/supplier-quotations/views/SupplierQuotationDetailView.vue'
import SupplierQuotationComparisonView from '../modules/purchase/supplier-quotations/views/SupplierQuotationComparisonView.vue'
import PurchaseOrderListView from '../modules/purchase/purchase-orders/views/PurchaseOrderListView.vue'
import PurchaseOrderCreateFromQuotationView from '../modules/purchase/purchase-orders/views/PurchaseOrderCreateFromQuotationView.vue'
import PurchaseOrderCreateManualView from '../modules/purchase/purchase-orders/views/PurchaseOrderCreateManualView.vue'
import PurchaseOrderDetailView from '../modules/purchase/purchase-orders/views/PurchaseOrderDetailView.vue'
import GoodsReceiptListView from '../modules/purchase/goods-receipts/views/GoodsReceiptListView.vue'
import GoodsReceiptCreateView from '../modules/purchase/goods-receipts/views/GoodsReceiptCreateView.vue'
import GoodsReceiptPartialReceiptView from '../modules/purchase/goods-receipts/views/GoodsReceiptPartialReceiptView.vue'
import GoodsReceiptDetailView from '../modules/purchase/goods-receipts/views/GoodsReceiptDetailView.vue'
import GoodsReceiptHistoryView from '../modules/purchase/goods-receipts/views/GoodsReceiptHistoryView.vue'
import PurchaseReturnListView from '../modules/purchase/purchase-returns/views/PurchaseReturnListView.vue'
import PurchaseReturnCreateView from '../modules/purchase/purchase-returns/views/PurchaseReturnCreateView.vue'
import PurchaseReturnDetailView from '../modules/purchase/purchase-returns/views/PurchaseReturnDetailView.vue'
import CycleCountPlanListView from '../modules/inventory/cycle-counts/views/CycleCountPlanListView.vue'
import CycleCountPlanCreateView from '../modules/inventory/cycle-counts/views/CycleCountPlanCreateView.vue'
import CycleCountPlanDetailView from '../modules/inventory/cycle-counts/views/CycleCountPlanDetailView.vue'
import CycleCountSheetView from '../modules/inventory/cycle-counts/views/CycleCountSheetView.vue'
import StockAdjustmentListView from '../modules/inventory/stock-adjustments/views/StockAdjustmentListView.vue'
import StockAdjustmentCreateView from '../modules/inventory/stock-adjustments/views/StockAdjustmentCreateView.vue'
import StockAdjustmentDetailView from '../modules/inventory/stock-adjustments/views/StockAdjustmentDetailView.vue'
import StockTransferListView from '../modules/inventory/stock-transfers/views/StockTransferListView.vue'
import StockTransferCreateView from '../modules/inventory/stock-transfers/views/StockTransferCreateView.vue'
import StockTransferDetailView from '../modules/inventory/stock-transfers/views/StockTransferDetailView.vue'
import LotListView from '../modules/inventory/lots/views/LotListView.vue'
import LotCreateView from '../modules/inventory/lots/views/LotCreateView.vue'
import LotDetailView from '../modules/inventory/lots/views/LotDetailView.vue'
import BatchListView from '../modules/inventory/batches/views/BatchListView.vue'
import BatchCreateView from '../modules/inventory/batches/views/BatchCreateView.vue'
import BatchDetailView from '../modules/inventory/batches/views/BatchDetailView.vue'
import SerialListView from '../modules/inventory/serials/views/SerialListView.vue'
import SerialCreateView from '../modules/inventory/serials/views/SerialCreateView.vue'
import SerialDetailView from '../modules/inventory/serials/views/SerialDetailView.vue'
import CostingLookupView from '../modules/inventory/costing/views/CostingLookupView.vue'
import CostingCreateView from '../modules/inventory/costing/views/CostingCreateView.vue'
import CostingDetailView from '../modules/inventory/costing/views/CostingDetailView.vue'
import BinListView from '../modules/warehouse-management/bins/views/BinListView.vue'
import WarehouseTaskListView from '../modules/warehouse-management/warehouse-tasks/views/WarehouseTaskListView.vue'
import WarehouseTaskDetailView from '../modules/warehouse-management/warehouse-tasks/views/WarehouseTaskDetailView.vue'
import PutAwayTaskListView from '../modules/warehouse-management/put-away/views/PutAwayTaskListView.vue'
import PutAwayTaskDetailView from '../modules/warehouse-management/put-away/views/PutAwayTaskDetailView.vue'
import PickListListView from '../modules/warehouse-management/picking/views/PickListListView.vue'
import PickListDetailView from '../modules/warehouse-management/picking/views/PickListDetailView.vue'
import WaveListView from '../modules/warehouse-management/waves/views/WaveListView.vue'
import WaveDetailView from '../modules/warehouse-management/waves/views/WaveDetailView.vue'
import CrossDockTaskListView from '../modules/warehouse-management/cross-dock/views/CrossDockTaskListView.vue'
import CrossDockTaskDetailView from '../modules/warehouse-management/cross-dock/views/CrossDockTaskDetailView.vue'
import AccountListView from '../modules/finance/accounts/views/AccountListView.vue'
import AccountTreeView from '../modules/finance/accounts/views/AccountTreeView.vue'
import FiscalYearListView from '../modules/finance/fiscal-years/views/FiscalYearListView.vue'
import FiscalYearDetailView from '../modules/finance/fiscal-years/views/FiscalYearDetailView.vue'
import PostingRuleListView from '../modules/finance/posting-rules/views/PostingRuleListView.vue'
import JournalEntryListView from '../modules/finance/journal-entries/views/JournalEntryListView.vue'
import JournalEntryDetailView from '../modules/finance/journal-entries/views/JournalEntryDetailView.vue'
import JournalRegisterView from '../modules/finance/journal-entries/views/JournalRegisterView.vue'
import GeneralLedgerDetailView from '../modules/finance/journal-entries/views/GeneralLedgerDetailView.vue'
import VoucherListView from '../modules/finance/vouchers/views/VoucherListView.vue'
import VoucherDetailView from '../modules/finance/vouchers/views/VoucherDetailView.vue'
import SupplierInvoiceListView from '../modules/finance/supplier-invoices/views/SupplierInvoiceListView.vue'
import SupplierInvoiceDetailView from '../modules/finance/supplier-invoices/views/SupplierInvoiceDetailView.vue'
import SupplierNoteListView from '../modules/finance/supplier-notes/views/SupplierNoteListView.vue'
import SupplierNoteDetailView from '../modules/finance/supplier-notes/views/SupplierNoteDetailView.vue'
import AgingView from '../modules/finance/accounts-payable/views/AgingView.vue'
import VendorStatementView from '../modules/finance/accounts-payable/views/VendorStatementView.vue'
import CustomerInvoiceListView from '../modules/finance/customer-invoices/views/CustomerInvoiceListView.vue'
import CustomerInvoiceDetailView from '../modules/finance/customer-invoices/views/CustomerInvoiceDetailView.vue'
import CustomerNoteListView from '../modules/finance/customer-notes/views/CustomerNoteListView.vue'
import CustomerNoteDetailView from '../modules/finance/customer-notes/views/CustomerNoteDetailView.vue'
import ArAgingView from '../modules/finance/accounts-receivable/views/AgingView.vue'
import CustomerStatementView from '../modules/finance/accounts-receivable/views/CustomerStatementView.vue'
import TrialBalanceView from '../modules/finance/ledger-balances/views/TrialBalanceView.vue'
import BalanceSheetView from '../modules/finance/ledger-balances/views/BalanceSheetView.vue'
import CashFlowStatementView from '../modules/finance/ledger-balances/views/CashFlowStatementView.vue'
import CashAccountListView from '../modules/finance/cash-accounts/views/CashAccountListView.vue'
import CashAccountDetailView from '../modules/finance/cash-accounts/views/CashAccountDetailView.vue'
import CashTransactionListView from '../modules/finance/cash-transactions/views/CashTransactionListView.vue'
import CashTransactionDetailView from '../modules/finance/cash-transactions/views/CashTransactionDetailView.vue'
import CashReconciliationView from '../modules/finance/cash-reconciliation/views/CashReconciliationView.vue'
import BankAccountListView from '../modules/finance/bank-accounts/views/BankAccountListView.vue'
import BankAccountDetailView from '../modules/finance/bank-accounts/views/BankAccountDetailView.vue'
import BankTransactionListView from '../modules/finance/bank-transactions/views/BankTransactionListView.vue'
import BankTransactionDetailView from '../modules/finance/bank-transactions/views/BankTransactionDetailView.vue'
import BankStatementListView from '../modules/finance/bank-statements/views/BankStatementListView.vue'
import BankStatementDetailView from '../modules/finance/bank-statements/views/BankStatementDetailView.vue'
import BankReconciliationView from '../modules/finance/bank-reconciliation/views/BankReconciliationView.vue'
import BudgetListView from '../modules/finance/budgets/views/BudgetListView.vue'
import BudgetCreateView from '../modules/finance/budgets/views/BudgetCreateView.vue'
import BudgetDetailView from '../modules/finance/budgets/views/BudgetDetailView.vue'
import BudgetVsActualView from '../modules/finance/budgets/views/BudgetVsActualView.vue'
import BudgetUtilizationView from '../modules/finance/budgets/views/BudgetUtilizationView.vue'
import BudgetVarianceView from '../modules/finance/budgets/views/BudgetVarianceView.vue'
import AssetCategoryListView from '../modules/finance/asset-categories/views/AssetCategoryListView.vue'
import FixedAssetListView from '../modules/finance/fixed-assets/views/FixedAssetListView.vue'
import FixedAssetDetailView from '../modules/finance/fixed-assets/views/FixedAssetDetailView.vue'
import DepreciationScheduleListView from '../modules/finance/depreciation/views/DepreciationScheduleListView.vue'
import DepreciationScheduleCreateView from '../modules/finance/depreciation/views/DepreciationScheduleCreateView.vue'
import DepreciationScheduleDetailView from '../modules/finance/depreciation/views/DepreciationScheduleDetailView.vue'
import DepreciationRunListView from '../modules/finance/depreciation/views/DepreciationRunListView.vue'
import DepreciationRunPreviewView from '../modules/finance/depreciation/views/DepreciationRunPreviewView.vue'
import DepreciationRunDetailView from '../modules/finance/depreciation/views/DepreciationRunDetailView.vue'
import DepreciationMethodsView from '../modules/finance/depreciation/views/DepreciationMethodsView.vue'
import ClosingDashboardView from '../modules/finance/closing/views/ClosingDashboardView.vue'
import ClosingReadinessView from '../modules/finance/closing/views/ClosingReadinessView.vue'
import PeriodClosingDetailView from '../modules/finance/closing/views/PeriodClosingDetailView.vue'
import YearEndClosingDetailView from '../modules/finance/closing/views/YearEndClosingDetailView.vue'
import ClosingHistoryView from '../modules/finance/closing/views/ClosingHistoryView.vue'
import ExchangeDifferenceDashboardView from '../modules/finance/exchange-difference/views/ExchangeDifferenceDashboardView.vue'
import ForeignCurrencyBalanceView from '../modules/finance/exchange-difference/views/ForeignCurrencyBalanceView.vue'
import RevaluationPreviewView from '../modules/finance/exchange-difference/views/RevaluationPreviewView.vue'
import RevaluationRunListView from '../modules/finance/exchange-difference/views/RevaluationRunListView.vue'
import RevaluationRunDetailView from '../modules/finance/exchange-difference/views/RevaluationRunDetailView.vue'
import ExchangeGainLossView from '../modules/finance/exchange-difference/views/ExchangeGainLossView.vue'
import RevaluationReversalView from '../modules/finance/exchange-difference/views/RevaluationReversalView.vue'
import TaxPostingDashboardView from '../modules/finance/tax-posting/views/TaxPostingDashboardView.vue'
import TaxPostingPreviewView from '../modules/finance/tax-posting/views/TaxPostingPreviewView.vue'
import TaxPostingHistoryView from '../modules/finance/tax-posting/views/TaxPostingHistoryView.vue'
import TaxAdjustmentView from '../modules/finance/tax-posting/views/TaxAdjustmentView.vue'
import TaxReversalView from '../modules/finance/tax-posting/views/TaxReversalView.vue'
import TaxPeriodStatusView from '../modules/finance/tax-posting/views/TaxPeriodStatusView.vue'
import TaxSettlementStatusView from '../modules/finance/tax-posting/views/TaxSettlementStatusView.vue'
import TaxAccountMappingsView from '../modules/finance/tax-posting/views/TaxAccountMappingsView.vue'
import FinancialDashboardView from '../modules/finance/dashboard/views/FinancialDashboardView.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', name: 'login', component: LoginView },
    {
      path: '/',
      component: DefaultLayout,
      meta: { requiresAuth: true },
      children: [
        { path: '', redirect: '/sales/quotations' },
        { path: 'sales/quotations', name: 'quotations', component: QuotationListView },
        { path: 'sales/quotations/new', name: 'quotation-create', component: QuotationCreateView },
        { path: 'sales/quotations/:id', name: 'quotation-detail', component: QuotationDetailView, props: true },
        { path: 'sales/orders', name: 'sales-orders', component: SalesOrderListView },
        { path: 'sales/orders/new', name: 'sales-order-create', component: SalesOrderCreateView },
        { path: 'sales/orders/:id', name: 'sales-order-detail', component: SalesOrderDetailView, props: true },
        { path: 'sales/orders/:id/edit', name: 'sales-order-edit', component: SalesOrderEditView, props: true },
        { path: 'sales/orders/:id/approval', name: 'sales-order-approval', component: ApprovalDetailView, props: true },
        { path: 'sales/approvals', name: 'approval-inbox', component: ApprovalInboxView },
        { path: 'sales/approvals/dashboard', name: 'approval-dashboard', component: ApprovalDashboardView },
        { path: 'inventory/reservations', name: 'inventory-reservations', component: ReservationListView },
        { path: 'inventory/reservations/:id', name: 'inventory-reservation-detail', component: ReservationDetailView, props: true },
        { path: 'inventory/dashboard', name: 'inventory-dashboard', component: ReservationDashboardView },
        { path: 'sales/shipments', name: 'sales-shipments', component: ShipmentListView },
        { path: 'sales/shipments/new', name: 'sales-shipment-create', component: ShipmentCreateView },
        { path: 'sales/shipments/:id', name: 'sales-shipment-detail', component: ShipmentDetailView, props: true },
        { path: 'sales/shipments/dashboard', name: 'sales-shipment-dashboard', component: ShipmentDashboardView },
        { path: 'sales/returns', name: 'sales-returns', component: SalesReturnListView },
        { path: 'sales/returns/new', name: 'sales-return-create', component: SalesReturnCreateView },
        { path: 'sales/returns/:id', name: 'sales-return-detail', component: SalesReturnDetailView, props: true },
        { path: 'sales/returns/dashboard', name: 'sales-return-dashboard', component: SalesReturnDashboardView },
        { path: 'sales/invoice-requests', name: 'invoice-requests', component: InvoiceRequestListView },
        { path: 'sales/invoice-requests/new', name: 'invoice-request-create', component: InvoiceRequestCreateView },
        { path: 'sales/invoice-requests/:id', name: 'invoice-request-detail', component: InvoiceRequestDetailView, props: true },
        { path: 'sales/customer-prices', name: 'customer-prices', component: CustomerPriceListView },
        { path: 'sales/customer-prices/new', name: 'customer-price-create', component: CustomerPriceCreateView },
        { path: 'sales/customer-prices/:id', name: 'customer-price-detail', component: CustomerPriceDetailView, props: true },
        { path: 'sales/promotions', name: 'promotions', component: PromotionListView },
        { path: 'sales/promotions/new', name: 'promotion-create', component: PromotionCreateView },
        { path: 'sales/promotions/:id', name: 'promotion-detail', component: PromotionDetailView, props: true },
        { path: 'sales/commission-plans', name: 'commission-plans', component: CommissionPlanListView },
        { path: 'sales/commission-plans/new', name: 'commission-plan-create', component: CommissionPlanCreateView },
        { path: 'sales/commission-plans/:id', name: 'commission-plan-detail', component: CommissionPlanDetailView, props: true },
        { path: 'sales/commission-calculations', name: 'commission-calculations', component: CommissionCalculationListView },
        {
          path: 'sales/commission-calculations/:id',
          name: 'commission-calculation-detail',
          component: CommissionCalculationDetailView,
          props: true
        },
        { path: 'core/reporting/definitions', name: 'report-definitions', component: ReportDefinitionListView },
        { path: 'core/reporting/definitions/new', name: 'report-definition-create', component: ReportDefinitionCreateView },
        { path: 'core/reporting/definitions/:id', name: 'report-definition-detail', component: ReportDefinitionDetailView, props: true },
        { path: 'core/reporting/executions', name: 'report-executions', component: ReportExecutionListView },
        { path: 'core/reporting/schedules', name: 'report-schedules', component: ReportScheduleListView },
        { path: 'core/reporting/schedules/new', name: 'report-schedule-create', component: ReportScheduleCreateView },
        { path: 'core/dashboards', name: 'dashboard-definitions', component: DashboardDefinitionListView },
        { path: 'core/dashboards/new', name: 'dashboard-definition-create', component: DashboardDefinitionCreateView },
        { path: 'core/dashboards/:id', name: 'dashboard-definition-detail', component: DashboardDefinitionDetailView, props: true },
        { path: 'core/import-export/import', name: 'import-wizard', component: ImportWizardView },
        { path: 'core/import-export/export', name: 'export-run', component: ExportRunView },
        { path: 'core/barcode/templates', name: 'barcode-templates', component: BarcodeTemplateListView },
        { path: 'core/barcode/definitions', name: 'barcode-definitions', component: BarcodeDefinitionListView },
        { path: 'core/barcode/operations', name: 'barcode-operations', component: BarcodeOperationsView },
        { path: 'core/rf-device/devices', name: 'rf-devices', component: RfDeviceListView },
        { path: 'purchase/purchase-requests', name: 'purchase-requests', component: PurchaseRequestListView },
        { path: 'purchase/purchase-requests/new', name: 'purchase-request-create', component: PurchaseRequestCreateView },
        { path: 'purchase/purchase-requests/:id', name: 'purchase-request-detail', component: PurchaseRequestDetailView, props: true },
        { path: 'purchase/rfqs', name: 'rfqs', component: RfqListView },
        { path: 'purchase/rfqs/new', name: 'rfq-create', component: RfqCreateView },
        { path: 'purchase/rfqs/:id', name: 'rfq-detail', component: RfqDetailView, props: true },
        { path: 'purchase/supplier-quotations', name: 'supplier-quotations', component: SupplierQuotationListView },
        { path: 'purchase/supplier-quotations/new', name: 'supplier-quotation-create', component: SupplierQuotationCreateView },
        { path: 'purchase/supplier-quotations/:id', name: 'supplier-quotation-detail', component: SupplierQuotationDetailView, props: true },
        {
          path: 'purchase/rfqs/:rfqId/supplier-quotations/comparison',
          name: 'supplier-quotation-comparison',
          component: SupplierQuotationComparisonView,
          props: true
        },
        { path: 'purchase/purchase-orders', name: 'purchase-orders', component: PurchaseOrderListView },
        { path: 'purchase/purchase-orders/new', name: 'purchase-order-create', component: PurchaseOrderCreateFromQuotationView },
        { path: 'purchase/purchase-orders/new-manual', name: 'purchase-order-create-manual', component: PurchaseOrderCreateManualView },
        { path: 'purchase/purchase-orders/:id', name: 'purchase-order-detail', component: PurchaseOrderDetailView, props: true },
        { path: 'purchase/goods-receipts', name: 'goods-receipts', component: GoodsReceiptListView },
        { path: 'purchase/goods-receipts/new', name: 'goods-receipt-create', component: GoodsReceiptCreateView },
        { path: 'purchase/goods-receipts/:id', name: 'goods-receipt-detail', component: GoodsReceiptDetailView, props: true },
        {
          path: 'purchase/purchase-orders/:purchaseOrderId/receive',
          name: 'goods-receipt-partial-receipt',
          component: GoodsReceiptPartialReceiptView,
          props: true
        },
        {
          path: 'purchase/purchase-orders/:purchaseOrderId/goods-receipts',
          name: 'goods-receipt-history',
          component: GoodsReceiptHistoryView,
          props: true
        },
        { path: 'purchase/purchase-returns', name: 'purchase-returns', component: PurchaseReturnListView },
        { path: 'purchase/purchase-returns/new', name: 'purchase-return-create', component: PurchaseReturnCreateView },
        { path: 'purchase/purchase-returns/:id', name: 'purchase-return-detail', component: PurchaseReturnDetailView, props: true },
        { path: 'inventory/cycle-counts', name: 'cycle-counts', component: CycleCountPlanListView },
        { path: 'inventory/cycle-counts/new', name: 'cycle-count-create', component: CycleCountPlanCreateView },
        { path: 'inventory/cycle-counts/:id', name: 'cycle-count-detail', component: CycleCountPlanDetailView, props: true },
        { path: 'inventory/cycle-counts/:id/count-sheet', name: 'cycle-count-sheet', component: CycleCountSheetView, props: true },
        { path: 'inventory/stock-adjustments', name: 'stock-adjustments', component: StockAdjustmentListView },
        { path: 'inventory/stock-adjustments/new', name: 'stock-adjustment-create', component: StockAdjustmentCreateView },
        { path: 'inventory/stock-adjustments/:id', name: 'stock-adjustment-detail', component: StockAdjustmentDetailView, props: true },
        { path: 'inventory/stock-transfers', name: 'stock-transfers', component: StockTransferListView },
        { path: 'inventory/stock-transfers/new', name: 'stock-transfer-create', component: StockTransferCreateView },
        { path: 'inventory/stock-transfers/:id', name: 'stock-transfer-detail', component: StockTransferDetailView, props: true },
        { path: 'inventory/lots', name: 'lots', component: LotListView },
        { path: 'inventory/lots/new', name: 'lot-create', component: LotCreateView },
        { path: 'inventory/lots/:id', name: 'lot-detail', component: LotDetailView, props: true },
        { path: 'inventory/batches', name: 'batches', component: BatchListView },
        { path: 'inventory/batches/new', name: 'batch-create', component: BatchCreateView },
        { path: 'inventory/batches/:id', name: 'batch-detail', component: BatchDetailView, props: true },
        { path: 'inventory/serials', name: 'serials', component: SerialListView },
        { path: 'inventory/serials/new', name: 'serial-create', component: SerialCreateView },
        { path: 'inventory/serials/:id', name: 'serial-detail', component: SerialDetailView, props: true },
        { path: 'inventory/costing', name: 'costing', component: CostingLookupView },
        { path: 'inventory/costing/new', name: 'costing-create', component: CostingCreateView },
        { path: 'inventory/costing/:id', name: 'costing-detail', component: CostingDetailView, props: true },
        { path: 'warehouse-management/bins', name: 'bins', component: BinListView },
        { path: 'warehouse-management/warehouse-tasks', name: 'warehouse-tasks', component: WarehouseTaskListView },
        { path: 'warehouse-management/warehouse-tasks/:id', name: 'warehouse-task-detail', component: WarehouseTaskDetailView, props: true },
        { path: 'warehouse-management/put-away-tasks', name: 'put-away-tasks', component: PutAwayTaskListView },
        { path: 'warehouse-management/put-away-tasks/:id', name: 'put-away-task-detail', component: PutAwayTaskDetailView, props: true },
        { path: 'warehouse-management/pick-lists', name: 'pick-lists', component: PickListListView },
        { path: 'warehouse-management/pick-lists/:id', name: 'pick-list-detail', component: PickListDetailView, props: true },
        { path: 'warehouse-management/waves', name: 'waves', component: WaveListView },
        { path: 'warehouse-management/waves/:id', name: 'wave-detail', component: WaveDetailView, props: true },
        { path: 'warehouse-management/cross-dock-tasks', name: 'cross-dock-tasks', component: CrossDockTaskListView },
        { path: 'warehouse-management/cross-dock-tasks/:id', name: 'cross-dock-task-detail', component: CrossDockTaskDetailView, props: true },
        { path: 'finance/accounts', name: 'finance-accounts', component: AccountListView },
        { path: 'finance/accounts/tree', name: 'finance-accounts-tree', component: AccountTreeView },
        { path: 'finance/fiscal-years', name: 'finance-fiscal-years', component: FiscalYearListView },
        { path: 'finance/fiscal-years/:id', name: 'finance-fiscal-year-detail', component: FiscalYearDetailView, props: true },
        { path: 'finance/posting-rules', name: 'finance-posting-rules', component: PostingRuleListView },
        { path: 'finance/journal-entries', name: 'finance-journal-entries', component: JournalEntryListView },
        { path: 'finance/journal-entries/:id', name: 'finance-journal-entry-detail', component: JournalEntryDetailView, props: true },
        { path: 'finance/journal-register', name: 'finance-journal-register', component: JournalRegisterView },
        { path: 'finance/general-ledger-detail', name: 'finance-general-ledger-detail', component: GeneralLedgerDetailView },
        { path: 'finance/trial-balance', name: 'finance-trial-balance', component: TrialBalanceView },
        { path: 'finance/balance-sheet', name: 'finance-balance-sheet', component: BalanceSheetView },
        { path: 'finance/cash-flow-statement', name: 'finance-cash-flow-statement', component: CashFlowStatementView },
        { path: 'finance/vouchers', name: 'finance-vouchers', component: VoucherListView },
        { path: 'finance/vouchers/:id', name: 'finance-voucher-detail', component: VoucherDetailView, props: true },
        { path: 'finance/supplier-invoices', name: 'finance-supplier-invoices', component: SupplierInvoiceListView },
        { path: 'finance/supplier-invoices/:id', name: 'finance-supplier-invoice-detail', component: SupplierInvoiceDetailView, props: true },
        { path: 'finance/supplier-notes', name: 'finance-supplier-notes', component: SupplierNoteListView },
        { path: 'finance/supplier-notes/:id', name: 'finance-supplier-note-detail', component: SupplierNoteDetailView, props: true },
        { path: 'finance/accounts-payable/aging', name: 'finance-ap-aging', component: AgingView },
        { path: 'finance/accounts-payable/vendor-statement', name: 'finance-ap-vendor-statement', component: VendorStatementView },
        { path: 'finance/customer-invoices', name: 'finance-customer-invoices', component: CustomerInvoiceListView },
        { path: 'finance/customer-invoices/:id', name: 'finance-customer-invoice-detail', component: CustomerInvoiceDetailView, props: true },
        { path: 'finance/customer-notes', name: 'finance-customer-notes', component: CustomerNoteListView },
        { path: 'finance/customer-notes/:id', name: 'finance-customer-note-detail', component: CustomerNoteDetailView, props: true },
        { path: 'finance/accounts-receivable/aging', name: 'finance-ar-aging', component: ArAgingView },
        { path: 'finance/accounts-receivable/customer-statement', name: 'finance-ar-customer-statement', component: CustomerStatementView },
        { path: 'finance/cash-accounts', name: 'finance-cash-accounts', component: CashAccountListView },
        { path: 'finance/cash-accounts/:id', name: 'finance-cash-account-detail', component: CashAccountDetailView, props: true },
        { path: 'finance/cash-transactions', name: 'finance-cash-transactions', component: CashTransactionListView },
        { path: 'finance/cash-transactions/:id', name: 'finance-cash-transaction-detail', component: CashTransactionDetailView, props: true },
        { path: 'finance/cash-reconciliation', name: 'finance-cash-reconciliation', component: CashReconciliationView },
        {
          path: 'finance/cash-reconciliation/:id',
          name: 'finance-cash-reconciliation-detail',
          component: CashReconciliationView,
          props: true
        },
        { path: 'finance/bank-accounts', name: 'finance-bank-accounts', component: BankAccountListView },
        { path: 'finance/bank-accounts/:id', name: 'finance-bank-account-detail', component: BankAccountDetailView, props: true },
        { path: 'finance/bank-transactions', name: 'finance-bank-transactions', component: BankTransactionListView },
        { path: 'finance/bank-transactions/:id', name: 'finance-bank-transaction-detail', component: BankTransactionDetailView, props: true },
        { path: 'finance/bank-statements', name: 'finance-bank-statements', component: BankStatementListView },
        { path: 'finance/bank-statements/:id', name: 'finance-bank-statement-detail', component: BankStatementDetailView, props: true },
        { path: 'finance/bank-reconciliation', name: 'finance-bank-reconciliation', component: BankReconciliationView },
        {
          path: 'finance/bank-reconciliation/:id',
          name: 'finance-bank-reconciliation-detail',
          component: BankReconciliationView,
          props: true
        },
        { path: 'finance/budgets', name: 'finance-budgets', component: BudgetListView },
        { path: 'finance/budgets/new', name: 'finance-budget-create', component: BudgetCreateView },
        { path: 'finance/budgets/:id', name: 'finance-budget-detail', component: BudgetDetailView, props: true },
        {
          path: 'finance/budgets/:id/budget-vs-actual',
          name: 'finance-budget-vs-actual',
          component: BudgetVsActualView,
          props: true
        },
        {
          path: 'finance/budgets/:id/utilization',
          name: 'finance-budget-utilization',
          component: BudgetUtilizationView,
          props: true
        },
        {
          path: 'finance/budgets/:id/variance',
          name: 'finance-budget-variance',
          component: BudgetVarianceView,
          props: true
        },
        { path: 'finance/asset-categories', name: 'finance-asset-categories', component: AssetCategoryListView },
        { path: 'finance/fixed-assets', name: 'finance-fixed-assets', component: FixedAssetListView },
        { path: 'finance/fixed-assets/:id', name: 'finance-fixed-asset-detail', component: FixedAssetDetailView, props: true },
        { path: 'finance/depreciation-methods', name: 'finance-depreciation-methods', component: DepreciationMethodsView },
        { path: 'finance/depreciation-schedules', name: 'finance-depreciation-schedules', component: DepreciationScheduleListView },
        {
          path: 'finance/depreciation-schedules/new',
          name: 'finance-depreciation-schedule-create',
          component: DepreciationScheduleCreateView
        },
        {
          path: 'finance/depreciation-schedules/:id',
          name: 'finance-depreciation-schedule-detail',
          component: DepreciationScheduleDetailView,
          props: true
        },
        { path: 'finance/depreciation-runs', name: 'finance-depreciation-runs', component: DepreciationRunListView },
        {
          path: 'finance/depreciation-runs/preview',
          name: 'finance-depreciation-run-preview',
          component: DepreciationRunPreviewView
        },
        {
          path: 'finance/depreciation-runs/:id',
          name: 'finance-depreciation-run-detail',
          component: DepreciationRunDetailView,
          props: true
        },
        { path: 'finance/closing', name: 'finance-closing-dashboard', component: ClosingDashboardView },
        { path: 'finance/closing/readiness', name: 'finance-closing-readiness', component: ClosingReadinessView },
        {
          path: 'finance/closing/period-closings/:id',
          name: 'finance-period-closing-detail',
          component: PeriodClosingDetailView,
          props: true
        },
        {
          path: 'finance/closing/year-end-closings/:id',
          name: 'finance-year-end-closing-detail',
          component: YearEndClosingDetailView,
          props: true
        },
        { path: 'finance/closing/history', name: 'finance-closing-history', component: ClosingHistoryView },
        {
          path: 'finance/exchange-difference',
          name: 'finance-exchange-difference-dashboard',
          component: ExchangeDifferenceDashboardView
        },
        {
          path: 'finance/foreign-currency-balances',
          name: 'finance-foreign-currency-balances',
          component: ForeignCurrencyBalanceView
        },
        {
          path: 'finance/revaluation-runs/preview',
          name: 'finance-revaluation-run-preview',
          component: RevaluationPreviewView
        },
        { path: 'finance/revaluation-runs', name: 'finance-revaluation-runs', component: RevaluationRunListView },
        {
          path: 'finance/revaluation-runs/:id',
          name: 'finance-revaluation-run-detail',
          component: RevaluationRunDetailView,
          props: true
        },
        {
          path: 'finance/revaluation-runs/:id/reverse',
          name: 'finance-revaluation-run-reverse',
          component: RevaluationReversalView,
          props: true
        },
        { path: 'finance/exchange-gain-loss', name: 'finance-exchange-gain-loss', component: ExchangeGainLossView },
        { path: 'finance/tax-posting', name: 'finance-tax-posting-dashboard', component: TaxPostingDashboardView },
        { path: 'finance/tax-postings/preview', name: 'finance-tax-posting-preview', component: TaxPostingPreviewView },
        { path: 'finance/tax-postings', name: 'finance-tax-postings', component: TaxPostingHistoryView },
        { path: 'finance/tax-postings/adjust', name: 'finance-tax-posting-adjustment', component: TaxAdjustmentView },
        {
          path: 'finance/tax-postings/:id/reverse',
          name: 'finance-tax-posting-reversal',
          component: TaxReversalView,
          props: true
        },
        { path: 'finance/tax-period-status', name: 'finance-tax-period-status', component: TaxPeriodStatusView },
        { path: 'finance/tax-settlement-status', name: 'finance-tax-settlement-status', component: TaxSettlementStatusView },
        { path: 'finance/tax-account-mappings', name: 'finance-tax-account-mappings', component: TaxAccountMappingsView },
        { path: 'finance/dashboard', name: 'finance-dashboard', component: FinancialDashboardView }
      ]
    }
  ]
})

router.beforeEach((to) => {
  const auth = useAuthStore()
  if (to.meta.requiresAuth && !auth.isAuthenticated) {
    return { name: 'login' }
  }
  return true
})

export default router
