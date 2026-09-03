<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import ProgressBar from 'primevue/progressbar'
import { budgetsApi } from '../api'
import BudgetAnalysisFilterBar from '../components/BudgetAnalysisFilterBar.vue'
import type { BudgetUtilizationDto } from '../types'

const route = useRoute()
const router = useRouter()
const id = route.params.id as string

const result = ref<BudgetUtilizationDto | null>(null)
const loading = ref(false)

const budgetVersionId = ref<string | null>(null)
const fiscalPeriodId = ref<string | null>(null)
const departmentId = ref<string | null>(null)
const category = ref<string | null>(null)

/** The bar is a visual aid over the backend's own percentage - it is clamped to 0-100 for display only and
 * never rounds or recomputes the figure shown numerically beside it. */
function barValue(percentage: number): number {
  return Math.max(0, Math.min(100, percentage))
}

function barSeverity(percentage: number): 'success' | 'warn' | 'danger' {
  if (percentage > 100) return 'danger'
  if (percentage >= 90) return 'warn'
  return 'success'
}

async function load() {
  loading.value = true
  try {
    result.value = await budgetsApi.utilization(id, {
      budgetVersionId: budgetVersionId.value,
      fiscalPeriodId: fiscalPeriodId.value,
      departmentId: departmentId.value,
      category: category.value
    })
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="budget-utilization">
    <div class="budget-utilization__header">
      <h1>Budget Utilization</h1>
      <Button label="Back to Budget" text icon="pi pi-arrow-left" @click="router.push({ name: 'finance-budget-detail', params: { id } })" />
    </div>

    <p class="budget-utilization__hint">
      Utilization is Actual divided by Budget per Account, computed live from the exact same two numbers Budget
      vs Actual reports - never a separately persisted metric, so it can never go stale. An Account with a Budget
      Line but no posted activity reads as 0%.
    </p>

    <BudgetAnalysisFilterBar
      :budget-definition-id="id"
      v-model:budgetVersionId="budgetVersionId"
      v-model:fiscalPeriodId="fiscalPeriodId"
      v-model:departmentId="departmentId"
      v-model:category="category"
      @change="load"
    />

    <p v-if="result" class="budget-utilization__version">Version v{{ result.versionNumber }}</p>

    <DataTable :value="result?.rows ?? []" :loading="loading" dataKey="accountId">
      <Column field="accountCode" header="Account Code" />
      <Column field="accountName" header="Account" />
      <Column header="Budget Amount">
        <template #body="{ data }">{{ data.budgetAmount.toFixed(2) }}</template>
      </Column>
      <Column header="Actual Amount">
        <template #body="{ data }">{{ data.actualAmount.toFixed(2) }}</template>
      </Column>
      <Column header="Utilization" style="min-width: 16rem">
        <template #body="{ data }">
          <div class="budget-utilization__bar">
            <ProgressBar
              :value="barValue(data.utilizationPercentage)"
              :showValue="false"
              :class="`budget-utilization__bar--${barSeverity(data.utilizationPercentage)}`"
            />
            <span>{{ data.utilizationPercentage.toFixed(1) }}%</span>
          </div>
        </template>
      </Column>
    </DataTable>

    <div v-if="result" class="budget-utilization__totals">
      <span>Total Budget: {{ result.totalBudgetAmount.toFixed(2) }}</span>
      <span>Total Actual: {{ result.totalActualAmount.toFixed(2) }}</span>
      <span>Total Utilization: {{ result.totalUtilizationPercentage.toFixed(1) }}%</span>
    </div>
  </div>
</template>

<style scoped>
.budget-utilization__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
.budget-utilization__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.budget-utilization__version {
  font-weight: 600;
  margin-bottom: 0.5rem;
}
.budget-utilization__bar {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}
.budget-utilization__bar :deep(.p-progressbar) {
  flex: 1;
  height: 0.75rem;
}
.budget-utilization__bar--success :deep(.p-progressbar-value) {
  background: var(--p-green-500, #22c55e);
}
.budget-utilization__bar--warn :deep(.p-progressbar-value) {
  background: var(--p-orange-500, #f97316);
}
.budget-utilization__bar--danger :deep(.p-progressbar-value) {
  background: var(--p-red-500, #e24c4c);
}
.budget-utilization__totals {
  display: flex;
  gap: 1.5rem;
  margin-top: 1rem;
  font-weight: 600;
}
</style>
