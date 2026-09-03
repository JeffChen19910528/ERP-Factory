<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { budgetsApi } from '../api'
import BudgetAnalysisFilterBar from '../components/BudgetAnalysisFilterBar.vue'
import type { BudgetVarianceDto } from '../types'

const route = useRoute()
const router = useRouter()
const id = route.params.id as string

const result = ref<BudgetVarianceDto | null>(null)
const loading = ref(false)

const budgetVersionId = ref<string | null>(null)
const fiscalPeriodId = ref<string | null>(null)
const departmentId = ref<string | null>(null)
const category = ref<string | null>(null)

/** Variance is Actual minus Budget: positive means Actual ran over the plan, negative means under it. */
function varianceSeverity(varianceAmount: number): 'danger' | 'success' | 'secondary' {
  if (varianceAmount > 0) return 'danger'
  if (varianceAmount < 0) return 'success'
  return 'secondary'
}

function varianceLabel(varianceAmount: number): string {
  if (varianceAmount > 0) return 'Over Budget'
  if (varianceAmount < 0) return 'Under Budget'
  return 'On Budget'
}

async function load() {
  loading.value = true
  try {
    result.value = await budgetsApi.variance(id, {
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
  <div class="budget-variance">
    <div class="budget-variance__header">
      <h1>Budget Variance</h1>
      <Button label="Back to Budget" text icon="pi pi-arrow-left" @click="router.push({ name: 'finance-budget-detail', params: { id } })" />
    </div>

    <p class="budget-variance__hint">
      Variance is Actual minus Budget in absolute terms and as a percentage of Budget - a pure projection over
      Budget vs Actual's own two numbers, with no new persisted state behind it.
    </p>

    <BudgetAnalysisFilterBar
      :budget-definition-id="id"
      v-model:budgetVersionId="budgetVersionId"
      v-model:fiscalPeriodId="fiscalPeriodId"
      v-model:departmentId="departmentId"
      v-model:category="category"
      @change="load"
    />

    <p v-if="result" class="budget-variance__version">Version v{{ result.versionNumber }}</p>

    <DataTable :value="result?.rows ?? []" :loading="loading" dataKey="accountId">
      <Column field="accountCode" header="Account Code" />
      <Column field="accountName" header="Account" />
      <Column header="Budget Amount">
        <template #body="{ data }">{{ data.budgetAmount.toFixed(2) }}</template>
      </Column>
      <Column header="Actual Amount">
        <template #body="{ data }">{{ data.actualAmount.toFixed(2) }}</template>
      </Column>
      <Column header="Variance">
        <template #body="{ data }">
          <span :class="data.varianceAmount > 0 ? 'budget-variance__over' : 'budget-variance__under'">
            {{ data.varianceAmount.toFixed(2) }}
          </span>
        </template>
      </Column>
      <Column header="Variance %">
        <template #body="{ data }">
          <span :class="data.varianceAmount > 0 ? 'budget-variance__over' : 'budget-variance__under'">
            {{ data.variancePercentage.toFixed(1) }}%
          </span>
        </template>
      </Column>
      <Column header="Result">
        <template #body="{ data }">
          <Tag :value="varianceLabel(data.varianceAmount)" :severity="varianceSeverity(data.varianceAmount)" />
        </template>
      </Column>
    </DataTable>

    <div v-if="result" class="budget-variance__totals">
      <span>Total Budget: {{ result.totalBudgetAmount.toFixed(2) }}</span>
      <span>Total Actual: {{ result.totalActualAmount.toFixed(2) }}</span>
      <span>Total Variance: {{ result.totalVarianceAmount.toFixed(2) }} ({{ result.totalVariancePercentage.toFixed(1) }}%)</span>
    </div>
  </div>
</template>

<style scoped>
.budget-variance__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
.budget-variance__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.budget-variance__version {
  font-weight: 600;
  margin-bottom: 0.5rem;
}
.budget-variance__over {
  color: var(--p-red-500, #e24c4c);
  font-weight: 600;
}
.budget-variance__under {
  color: var(--p-green-600, #16a34a);
  font-weight: 600;
}
.budget-variance__totals {
  display: flex;
  gap: 1.5rem;
  margin-top: 1rem;
  font-weight: 600;
}
</style>
