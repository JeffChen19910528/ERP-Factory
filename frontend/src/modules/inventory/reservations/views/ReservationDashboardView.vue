<script setup lang="ts">
import { onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import { t } from '../../../../i18n/en'
import { inventoryStockApi } from '../api'
import type { InventoryDashboardDto } from '../types'

const dashboard = ref<InventoryDashboardDto | null>(null)

onMounted(async () => {
  dashboard.value = await inventoryStockApi.getDashboard()
})
</script>

<template>
  <div v-if="dashboard" class="inventory-dashboard">
    <h1>{{ t('reservation.dashboardTitle') }}</h1>
    <div class="inventory-dashboard__cards">
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.totalReservedQuantity }}</span>
        <span class="inventory-dashboard__label">Reserved Stock</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.totalAvailableQuantity }}</span>
        <span class="inventory-dashboard__label">Available Stock</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.totalOnHandQuantity }}</span>
        <span class="inventory-dashboard__label">On-Hand Stock</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.activeReservationCount }}</span>
        <span class="inventory-dashboard__label">Active Reservations</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.partiallyReservedCount }}</span>
        <span class="inventory-dashboard__label">Partially Reserved</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.expiredReservationCount }}</span>
        <span class="inventory-dashboard__label">Expired Reservations</span>
      </div>
      <div class="inventory-dashboard__card">
        <span class="inventory-dashboard__value">{{ dashboard.reservationUtilizationPercentage.toFixed(1) }}%</span>
        <span class="inventory-dashboard__label">Reservation Utilization</span>
      </div>
    </div>

    <h2>Warehouse Reservation Statistics</h2>
    <DataTable :value="dashboard.warehouseStatistics" dataKey="warehouseId">
      <Column field="warehouseId" :header="t('reservation.warehouse')" />
      <Column field="activeReservationCount" header="Active Reservations" />
      <Column field="reservedQuantity" header="Reserved Quantity" />
    </DataTable>
  </div>
</template>

<style scoped>
.inventory-dashboard__cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
  gap: 1rem;
  margin: 1rem 0 1.5rem;
}
.inventory-dashboard__card {
  display: flex;
  flex-direction: column;
  padding: 1rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.5rem;
}
.inventory-dashboard__value {
  font-size: 2rem;
  font-weight: 700;
}
.inventory-dashboard__label {
  color: var(--p-text-muted-color, #666);
}
</style>
