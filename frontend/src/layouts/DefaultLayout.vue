<script setup lang="ts">
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import { useAuthStore } from '../stores/auth'

const router = useRouter()
const auth = useAuthStore()

function logout() {
  auth.logout()
  router.push('/login')
}
</script>

<template>
  <div class="app-shell">
    <header class="app-shell__nav">
      <span class="app-shell__brand">ERP Factory</span>
      <nav>
        <router-link to="/sales/quotations">Quotations</router-link>
        <router-link to="/sales/orders">Sales Orders</router-link>
        <router-link to="/sales/approvals">Approvals</router-link>
        <router-link to="/sales/approvals/dashboard">Dashboard</router-link>
        <router-link to="/inventory/reservations">Reservations</router-link>
        <router-link to="/inventory/dashboard">Inventory Dashboard</router-link>
        <router-link to="/sales/shipments">Shipments</router-link>
        <router-link to="/sales/shipments/dashboard">Shipment Dashboard</router-link>
        <router-link to="/sales/returns">Returns</router-link>
        <router-link to="/sales/returns/dashboard">Return Dashboard</router-link>
        <router-link to="/sales/invoice-requests">Invoice Requests</router-link>
        <router-link to="/sales/customer-prices">Customer Pricing</router-link>
        <router-link to="/sales/promotions">Promotions</router-link>
        <router-link to="/sales/commission-plans">Commission Plans</router-link>
        <router-link to="/sales/commission-calculations">Commissions</router-link>
        <router-link to="/purchase/purchase-requests">Purchase Requests</router-link>
        <router-link to="/purchase/rfqs">RFQs</router-link>
        <router-link to="/purchase/supplier-quotations">Supplier Quotations</router-link>
        <router-link to="/purchase/purchase-orders">Purchase Orders</router-link>
        <router-link to="/purchase/goods-receipts">Goods Receipts</router-link>
        <router-link to="/purchase/purchase-returns">Purchase Returns</router-link>
        <router-link to="/inventory/cycle-counts">Cycle Counts</router-link>
        <router-link to="/inventory/stock-adjustments">Stock Adjustments</router-link>
        <router-link to="/inventory/stock-transfers">Stock Transfers</router-link>
        <router-link to="/inventory/lots">Lots</router-link>
        <router-link to="/inventory/batches">Batches</router-link>
        <router-link to="/inventory/serials">Serial Numbers</router-link>
        <router-link to="/inventory/costing">Costing</router-link>
        <router-link to="/warehouse-management/bins">Bins</router-link>
        <router-link to="/warehouse-management/warehouse-tasks">Warehouse Tasks</router-link>
        <router-link to="/warehouse-management/put-away-tasks">Put-away</router-link>
        <router-link to="/warehouse-management/pick-lists">Picking</router-link>
        <router-link to="/warehouse-management/waves">Waves</router-link>
        <router-link to="/warehouse-management/cross-dock-tasks">Cross Dock</router-link>
        <router-link to="/finance/accounts">Chart of Accounts</router-link>
        <router-link to="/finance/accounts/tree">Account Tree</router-link>
        <router-link to="/finance/fiscal-years">Fiscal Years</router-link>
        <router-link to="/finance/posting-rules">Posting Rules</router-link>
        <router-link to="/finance/journal-entries">Journal Entries</router-link>
        <router-link to="/finance/journal-register">Journal Register</router-link>
        <router-link to="/finance/trial-balance">Trial Balance</router-link>
        <router-link to="/finance/vouchers">Vouchers</router-link>
        <router-link to="/finance/supplier-invoices">Supplier Invoices</router-link>
        <router-link to="/finance/supplier-notes">Credit / Debit Notes</router-link>
        <router-link to="/finance/accounts-payable/aging">AP Aging</router-link>
        <router-link to="/finance/accounts-payable/vendor-statement">Vendor Statement</router-link>
        <router-link to="/finance/customer-invoices">Customer Invoices</router-link>
        <router-link to="/finance/customer-notes">Customer Credit / Debit Notes</router-link>
        <router-link to="/finance/accounts-receivable/aging">AR Aging</router-link>
        <router-link to="/finance/accounts-receivable/customer-statement">Customer Statement</router-link>
        <router-link to="/finance/cash-accounts">Cash Accounts</router-link>
        <router-link to="/finance/cash-transactions">Cash Transactions</router-link>
        <router-link to="/finance/cash-reconciliation">Cash Reconciliation</router-link>
        <router-link to="/finance/bank-accounts">Bank Accounts</router-link>
        <router-link to="/finance/bank-transactions">Bank Transactions</router-link>
        <router-link to="/finance/bank-statements">Bank Statements</router-link>
        <router-link to="/finance/bank-reconciliation">Bank Reconciliation</router-link>
        <router-link to="/finance/budgets">Budgets</router-link>
        <router-link to="/finance/asset-categories">Asset Categories</router-link>
        <router-link to="/finance/fixed-assets">Fixed Assets</router-link>
        <router-link to="/finance/depreciation-schedules">Depreciation Schedules</router-link>
        <router-link to="/finance/depreciation-runs">Depreciation Runs</router-link>
        <router-link to="/finance/depreciation-methods">Depreciation Methods</router-link>
        <router-link to="/finance/closing">Financial Closing</router-link>
        <router-link to="/finance/exchange-difference">Exchange Difference</router-link>
        <router-link to="/finance/foreign-currency-balances">Foreign Currency Balances</router-link>
        <router-link to="/finance/revaluation-runs">Revaluation Runs</router-link>
        <router-link to="/finance/exchange-gain-loss">Exchange Gain / Loss</router-link>
        <router-link to="/core/barcode/templates">Barcode Templates</router-link>
        <router-link to="/core/barcode/definitions">Barcode Definitions</router-link>
        <router-link to="/core/barcode/operations">Barcode Operations</router-link>
        <router-link to="/core/rf-device/devices">RF Devices</router-link>
      </nav>
      <Button label="Sign out" text @click="logout" />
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
.app-shell__content {
  padding: 1.5rem;
}
</style>
