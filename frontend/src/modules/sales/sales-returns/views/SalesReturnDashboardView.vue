<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { t } from '../../../../i18n/en'
import { salesReturnsApi } from '../api'
import type { SalesReturnDashboardDto } from '../types'

const dashboard = ref<SalesReturnDashboardDto | null>(null)

onMounted(async () => {
  dashboard.value = await salesReturnsApi.getDashboard()
})
</script>

<template>
  <div v-if="dashboard" class="sales-return-dashboard">
    <h1>{{ t('salesReturn.dashboardTitle') }}</h1>
    <div class="sales-return-dashboard__cards">
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.pendingApprovalCount }}</span>
        <span class="sales-return-dashboard__label">Pending Approval</span>
      </div>
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.approvedCount }}</span>
        <span class="sales-return-dashboard__label">Approved</span>
      </div>
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.rejectedCount }}</span>
        <span class="sales-return-dashboard__label">Rejected</span>
      </div>
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.cancelledCount }}</span>
        <span class="sales-return-dashboard__label">Cancelled</span>
      </div>
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.pendingApprovalTotalAmount }}</span>
        <span class="sales-return-dashboard__label">Pending Amount</span>
      </div>
      <div class="sales-return-dashboard__card">
        <span class="sales-return-dashboard__value">{{ dashboard.approvedTotalAmount }}</span>
        <span class="sales-return-dashboard__label">Approved Amount</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.sales-return-dashboard__cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
  gap: 1rem;
  margin-top: 1rem;
}
.sales-return-dashboard__card {
  display: flex;
  flex-direction: column;
  padding: 1rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.5rem;
}
.sales-return-dashboard__value {
  font-size: 2rem;
  font-weight: 700;
}
.sales-return-dashboard__label {
  color: var(--p-text-muted-color, #666);
}
</style>
