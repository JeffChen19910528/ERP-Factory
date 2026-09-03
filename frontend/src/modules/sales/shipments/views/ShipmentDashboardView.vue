<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { t } from '../../../../i18n/en'
import { shipmentsApi } from '../api'
import type { ShipmentDashboardDto } from '../types'

const dashboard = ref<ShipmentDashboardDto | null>(null)

onMounted(async () => {
  dashboard.value = await shipmentsApi.getDashboard()
})
</script>

<template>
  <div v-if="dashboard" class="shipment-dashboard">
    <h1>{{ t('shipment.dashboardTitle') }}</h1>
    <div class="shipment-dashboard__cards">
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.pendingShipmentCount }}</span>
        <span class="shipment-dashboard__label">Pending Shipment</span>
      </div>
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.pickingTaskCount }}</span>
        <span class="shipment-dashboard__label">Picking Tasks</span>
      </div>
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.packingTaskCount }}</span>
        <span class="shipment-dashboard__label">Packing Tasks</span>
      </div>
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.todaysShipmentCount }}</span>
        <span class="shipment-dashboard__label">Today's Shipments</span>
      </div>
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.delayedShipmentCount }}</span>
        <span class="shipment-dashboard__label">Delayed Shipments</span>
      </div>
      <div class="shipment-dashboard__card">
        <span class="shipment-dashboard__value">{{ dashboard.deliveredOrderCount }}</span>
        <span class="shipment-dashboard__label">Delivered Orders</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.shipment-dashboard__cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
  gap: 1rem;
  margin-top: 1rem;
}
.shipment-dashboard__card {
  display: flex;
  flex-direction: column;
  padding: 1rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.5rem;
}
.shipment-dashboard__value {
  font-size: 2rem;
  font-weight: 700;
}
.shipment-dashboard__label {
  color: var(--p-text-muted-color, #666);
}
</style>
