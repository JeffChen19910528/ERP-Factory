<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import { budgetsApi } from '../api'
import BudgetAnalysisFilterBar from '../components/BudgetAnalysisFilterBar.vue'
import type { BudgetVsActualDto } from '../types'

const route = useRoute()
const router = useRouter()
const id = route.params.id as string

const result = ref<BudgetVsActualDto | null>(null)
const loading = ref(false)

const budgetVersionId = ref<string | null>(null)
const fiscalPeriodId = ref<string | null>(null)
const departmentId = ref<string | null>(null)
const category = ref<string | null>(null)

async function load() {
  loading.value = true
  try {
    result.value = await budgetsApi.budgetVsActual(id, {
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
  <div class="budget-vs-actual">
    <div class="budget-vs-actual__header">
      <h1>Budget vs Actual</h1>
      <Button label="Back to Budget" text icon="pi pi-arrow-left" @click="router.push({ name: 'finance-budget-detail', params: { id } })" />
    </div>

    <p class="budget-vs-actual__hint">
      Actual is read from the Ledger Balance projection alone, signed in each Account's own normal-balance
      direction - the identical convention Trial Balance uses. A Department filter narrows the Budget side only,
      because Ledger Balance carries no Department dimension today: below the Account and Fiscal Period grain
      this is a Budget-side comparison, a documented limitation rather than an invented actual-side dimension.
    </p>

    <BudgetAnalysisFilterBar
      :budget-definition-id="id"
      v-model:budgetVersionId="budgetVersionId"
      v-model:fiscalPeriodId="fiscalPeriodId"
      v-model:departmentId="departmentId"
      v-model:category="category"
      @change="load"
    />

    <p v-if="result" class="budget-vs-actual__version">Version v{{ result.versionNumber }}</p>

    <DataTable :value="result?.rows ?? []" :loading="loading" dataKey="accountId">
      <Column field="accountCode" header="Account Code" />
      <Column field="accountName" header="Account" />
      <Column field="accountGroup" header="Account Group" />
      <Column header="Budget Amount">
        <template #body="{ data }">{{ data.budgetAmount.toFixed(2) }}</template>
      </Column>
      <Column header="Actual Amount">
        <template #body="{ data }">{{ data.actualAmount.toFixed(2) }}</template>
      </Column>
    </DataTable>

    <div v-if="result" class="budget-vs-actual__totals">
      <span>Total Budget: {{ result.totalBudgetAmount.toFixed(2) }}</span>
      <span>Total Actual: {{ result.totalActualAmount.toFixed(2) }}</span>
    </div>
  </div>
</template>

<style scoped>
.budget-vs-actual__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}
.budget-vs-actual__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.budget-vs-actual__version {
  font-weight: 600;
  margin-bottom: 0.5rem;
}
.budget-vs-actual__totals {
  display: flex;
  gap: 1.5rem;
  margin-top: 1rem;
  font-weight: 600;
}
</style>
