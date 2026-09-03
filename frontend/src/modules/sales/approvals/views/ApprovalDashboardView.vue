<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { approvalsApi } from '../api'
import type { ApprovalDashboardDto } from '../types'

const dashboard = ref<ApprovalDashboardDto | null>(null)

onMounted(async () => {
  dashboard.value = await approvalsApi.getDashboard()
})
</script>

<template>
  <div v-if="dashboard" class="approval-dashboard">
    <h1>Approval Dashboard</h1>
    <div class="approval-dashboard__cards">
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.pendingCount }}</span>
        <span class="approval-dashboard__label">Pending Approval</span>
      </div>
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.approvedCount }}</span>
        <span class="approval-dashboard__label">Approved</span>
      </div>
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.rejectedCount }}</span>
        <span class="approval-dashboard__label">Rejected Orders</span>
      </div>
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.recalledCount }}</span>
        <span class="approval-dashboard__label">Recalled</span>
      </div>
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.pendingTotalAmount }}</span>
        <span class="approval-dashboard__label">Pending Amount</span>
      </div>
      <div class="approval-dashboard__card">
        <span class="approval-dashboard__value">{{ dashboard.averageApprovalHours?.toFixed(1) ?? '-' }}</span>
        <span class="approval-dashboard__label">Avg. Approval Hours</span>
      </div>
    </div>
  </div>
</template>

<style scoped>
.approval-dashboard__cards {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
  gap: 1rem;
  margin-top: 1rem;
}
.approval-dashboard__card {
  display: flex;
  flex-direction: column;
  padding: 1rem;
  border: 1px solid var(--p-surface-border, #ddd);
  border-radius: 0.5rem;
}
.approval-dashboard__value {
  font-size: 2rem;
  font-weight: 700;
}
.approval-dashboard__label {
  color: var(--p-text-muted-color, #666);
}
</style>
