<script setup lang="ts">
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Select from 'primevue/select'
import { useAuthStore } from '../stores/auth'
import { t, locale, setLocale, availableLocales } from '../i18n'
import type { Locale } from '../i18n'

const router = useRouter()
const auth = useAuthStore()

function logout() {
  auth.logout()
  router.push('/login')
}

function onLocaleChange(value: Locale) {
  setLocale(value)
}
</script>

<template>
  <div class="app-shell">
    <header class="app-shell__nav">
      <span class="app-shell__brand">{{ t('common.brand') }}</span>
      <nav>
        <router-link to="/sales/quotations">{{ t('nav.sales.quotations') }}</router-link>
        <router-link to="/sales/orders">{{ t('nav.sales.salesOrders') }}</router-link>
        <router-link to="/sales/approvals">{{ t('nav.sales.approvals') }}</router-link>
        <router-link to="/sales/approvals/dashboard">{{ t('nav.sales.approvalsDashboard') }}</router-link>
        <router-link to="/inventory/reservations">{{ t('nav.inventory.reservations') }}</router-link>
        <router-link to="/inventory/dashboard">{{ t('nav.inventory.dashboard') }}</router-link>
        <router-link to="/sales/shipments">{{ t('nav.sales.shipments') }}</router-link>
        <router-link to="/sales/shipments/dashboard">{{ t('nav.sales.shipmentDashboard') }}</router-link>
        <router-link to="/sales/returns">{{ t('nav.sales.returns') }}</router-link>
        <router-link to="/sales/returns/dashboard">{{ t('nav.sales.returnDashboard') }}</router-link>
        <router-link to="/sales/invoice-requests">{{ t('nav.sales.invoiceRequests') }}</router-link>
        <router-link to="/sales/customer-prices">{{ t('nav.sales.customerPricing') }}</router-link>
        <router-link to="/sales/promotions">{{ t('nav.sales.promotions') }}</router-link>
        <router-link to="/sales/commission-plans">{{ t('nav.sales.commissionPlans') }}</router-link>
        <router-link to="/sales/commission-calculations">{{ t('nav.sales.commissionCalculations') }}</router-link>
        <router-link to="/purchase/purchase-requests">{{ t('nav.purchase.purchaseRequests') }}</router-link>
        <router-link to="/purchase/rfqs">{{ t('nav.purchase.rfqs') }}</router-link>
        <router-link to="/purchase/supplier-quotations">{{ t('nav.purchase.supplierQuotations') }}</router-link>
        <router-link to="/purchase/purchase-orders">{{ t('nav.purchase.purchaseOrders') }}</router-link>
        <router-link to="/purchase/goods-receipts">{{ t('nav.purchase.goodsReceipts') }}</router-link>
        <router-link to="/purchase/purchase-returns">{{ t('nav.purchase.purchaseReturns') }}</router-link>
        <router-link to="/inventory/cycle-counts">{{ t('nav.inventory.cycleCounts') }}</router-link>
        <router-link to="/inventory/stock-adjustments">{{ t('nav.inventory.stockAdjustments') }}</router-link>
        <router-link to="/inventory/stock-transfers">{{ t('nav.inventory.stockTransfers') }}</router-link>
        <router-link to="/inventory/lots">{{ t('nav.inventory.lots') }}</router-link>
        <router-link to="/inventory/batches">{{ t('nav.inventory.batches') }}</router-link>
        <router-link to="/inventory/serials">{{ t('nav.inventory.serials') }}</router-link>
        <router-link to="/inventory/costing">{{ t('nav.inventory.costing') }}</router-link>
        <router-link to="/warehouse-management/bins">{{ t('nav.warehouse.bins') }}</router-link>
        <router-link to="/warehouse-management/warehouse-tasks">{{ t('nav.warehouse.warehouseTasks') }}</router-link>
        <router-link to="/warehouse-management/put-away-tasks">{{ t('nav.warehouse.putAway') }}</router-link>
        <router-link to="/warehouse-management/pick-lists">{{ t('nav.warehouse.picking') }}</router-link>
        <router-link to="/warehouse-management/waves">{{ t('nav.warehouse.waves') }}</router-link>
        <router-link to="/warehouse-management/cross-dock-tasks">{{ t('nav.warehouse.crossDock') }}</router-link>
        <router-link to="/finance/accounts">{{ t('nav.finance.accounts') }}</router-link>
        <router-link to="/finance/accounts/tree">{{ t('nav.finance.accountTree') }}</router-link>
        <router-link to="/finance/fiscal-years">{{ t('nav.finance.fiscalYears') }}</router-link>
        <router-link to="/finance/posting-rules">{{ t('nav.finance.postingRules') }}</router-link>
        <router-link to="/finance/journal-entries">{{ t('nav.finance.journalEntries') }}</router-link>
        <router-link to="/finance/journal-register">{{ t('nav.finance.journalRegister') }}</router-link>
        <router-link to="/finance/trial-balance">{{ t('nav.finance.trialBalance') }}</router-link>
        <router-link to="/finance/vouchers">{{ t('nav.finance.vouchers') }}</router-link>
        <router-link to="/finance/supplier-invoices">{{ t('nav.finance.supplierInvoices') }}</router-link>
        <router-link to="/finance/supplier-notes">{{ t('nav.finance.supplierNotes') }}</router-link>
        <router-link to="/finance/accounts-payable/aging">{{ t('nav.finance.apAging') }}</router-link>
        <router-link to="/finance/accounts-payable/vendor-statement">{{ t('nav.finance.vendorStatement') }}</router-link>
        <router-link to="/finance/customer-invoices">{{ t('nav.finance.customerInvoices') }}</router-link>
        <router-link to="/finance/customer-notes">{{ t('nav.finance.customerNotes') }}</router-link>
        <router-link to="/finance/accounts-receivable/aging">{{ t('nav.finance.arAging') }}</router-link>
        <router-link to="/finance/accounts-receivable/customer-statement">{{ t('nav.finance.customerStatement') }}</router-link>
        <router-link to="/finance/cash-accounts">{{ t('nav.finance.cashAccounts') }}</router-link>
        <router-link to="/finance/cash-transactions">{{ t('nav.finance.cashTransactions') }}</router-link>
        <router-link to="/finance/cash-reconciliation">{{ t('nav.finance.cashReconciliation') }}</router-link>
        <router-link to="/finance/bank-accounts">{{ t('nav.finance.bankAccounts') }}</router-link>
        <router-link to="/finance/bank-transactions">{{ t('nav.finance.bankTransactions') }}</router-link>
        <router-link to="/finance/bank-statements">{{ t('nav.finance.bankStatements') }}</router-link>
        <router-link to="/finance/bank-reconciliation">{{ t('nav.finance.bankReconciliation') }}</router-link>
        <router-link to="/finance/budgets">{{ t('nav.finance.budgets') }}</router-link>
        <router-link to="/finance/asset-categories">{{ t('nav.finance.assetCategories') }}</router-link>
        <router-link to="/finance/fixed-assets">{{ t('nav.finance.fixedAssets') }}</router-link>
        <router-link to="/finance/depreciation-schedules">{{ t('nav.finance.depreciationSchedules') }}</router-link>
        <router-link to="/finance/depreciation-runs">{{ t('nav.finance.depreciationRuns') }}</router-link>
        <router-link to="/finance/depreciation-methods">{{ t('nav.finance.depreciationMethods') }}</router-link>
        <router-link to="/finance/closing">{{ t('nav.finance.closing') }}</router-link>
        <router-link to="/finance/exchange-difference">{{ t('nav.finance.exchangeDifference') }}</router-link>
        <router-link to="/finance/foreign-currency-balances">{{ t('nav.finance.foreignCurrencyBalances') }}</router-link>
        <router-link to="/finance/revaluation-runs">{{ t('nav.finance.revaluationRuns') }}</router-link>
        <router-link to="/finance/exchange-gain-loss">{{ t('nav.finance.exchangeGainLoss') }}</router-link>
        <router-link to="/core/barcode/templates">{{ t('nav.core.barcodeTemplates') }}</router-link>
        <router-link to="/core/barcode/definitions">{{ t('nav.core.barcodeDefinitions') }}</router-link>
        <router-link to="/core/barcode/operations">{{ t('nav.core.barcodeOperations') }}</router-link>
        <router-link to="/core/rf-device/devices">{{ t('nav.core.rfDevices') }}</router-link>
      </nav>
      <Select
        class="app-shell__locale"
        :modelValue="locale"
        :options="availableLocales"
        optionLabel="label"
        optionValue="code"
        :aria-label="t('common.language')"
        @update:modelValue="onLocaleChange"
      />
      <Button :label="t('common.signOut')" text @click="logout" />
    </header>
    <main class="app-shell__content">
      <router-view />
    </main>
  </div>
</template>

<style scoped>
.app-shell__nav {
  display: flex;
  align-items: center;
  gap: 1.5rem;
  padding: 0.75rem 1.5rem;
  border-bottom: 1px solid var(--p-surface-border, #ddd);
}
.app-shell__brand {
  font-weight: 700;
}
.app-shell__locale {
  width: 9rem;
  flex-shrink: 0;
}
.app-shell__content {
  padding: 1.5rem;
}
</style>
