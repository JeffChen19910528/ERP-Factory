<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { budgetsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import { BUDGET_DEFINITION_STATUSES, BUDGET_SCENARIOS, type BudgetDefinitionDto } from '../types'
import { budgetStatusSeverity } from '../status'
import type { FiscalYearDto } from '../../fiscal-years/types'

const router = useRouter()
const auth = useAuthStore()

const definitions = ref<BudgetDefinitionDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const loading = ref(false)

const filterFiscalYearId = ref<string | null>(null)
const filterScenario = ref<string | null>(null)
const filterStatus = ref<string | null>(null)

const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const fiscalYearOptions = computed(() => fiscalYears.value.map((year) => ({ label: year.code, value: year.id })))

function fiscalYearLabel(id: string): string {
  const option = fiscalYearOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

async function load() {
  loading.value = true
  try {
    const result = await budgetsApi.search(page.value, pageSize.value, {
      fiscalYearId: filterFiscalYearId.value,
      scenario: filterScenario.value,
      status: filterStatus.value
    })
    definitions.value = result.items
    totalRecords.value = result.totalCount
  } finally {
    loading.value = false
  }
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

function onPage(event: { page: number; rows: number }) {
  page.value = event.page + 1
  pageSize.value = event.rows
  load()
}

function openDetail(definition: BudgetDefinitionDto) {
  router.push({ name: 'finance-budget-detail', params: { id: definition.id } })
}

watch([filterFiscalYearId, filterScenario, filterStatus], () => {
  page.value = 1
  load()
})

onMounted(() => {
  load()
  loadFiscalYears()
})
</script>

<template>
  <div class="budget-list">
    <div class="budget-list__header">
      <h1>Budgets</h1>
      <Button
        v-if="auth.hasPermission('Finance.Budget.Create')"
        label="New Budget"
        icon="pi pi-plus"
        @click="router.push({ name: 'finance-budget-create' })"
      />
    </div>

    <p class="budget-list__hint">
      A Budget Definition owns planning and control data only - it never writes to General Ledger, Journal or
      Voucher, and never creates a Journal Entry. Actual figures are always derived read-only from the existing
      Ledger Balance projection.
    </p>

    <div class="budget-list__filters">
      <Select
        v-model="filterFiscalYearId" :options="fiscalYearOptions" optionLabel="label" optionValue="value"
        placeholder="All Fiscal Years" showClear filter
      />
      <Select v-model="filterScenario" :options="BUDGET_SCENARIOS" placeholder="All Scenarios" showClear />
      <Select v-model="filterStatus" :options="BUDGET_DEFINITION_STATUSES" placeholder="All Statuses" showClear />
    </div>

    <DataTable
      :value="definitions"
      :loading="loading"
      dataKey="id"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
    >
      <Column field="name" header="Name" />
      <Column header="Fiscal Year">
        <template #body="{ data }">{{ fiscalYearLabel(data.fiscalYearId) }}</template>
      </Column>
      <Column field="scenario" header="Scenario" />
      <Column header="Current Version">
        <template #body="{ data }">v{{ data.currentVersionNumber }}</template>
      </Column>
      <Column header="Total Amount">
        <template #body="{ data }">{{ data.currentVersionTotalAmount }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="budgetStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.budget-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.budget-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.budget-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
