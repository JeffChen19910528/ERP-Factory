<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Select from 'primevue/select'
import Tag from 'primevue/tag'
import { ledgerBalancesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { CashFlowLineDto, CashFlowStatementDto } from '../types'

const fiscalYears = ref<FiscalYearDto[]>([])
const selectedFiscalPeriodId = ref<string | null>(null)
const statement = ref<CashFlowStatementDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

interface Row2 extends CashFlowLineDto {
  section: string
}

const rows = computed<Row2[]>(() => {
  if (!statement.value) return []
  return [
    ...statement.value.operatingLines.map((l) => ({ ...l, section: 'Operating' })),
    ...statement.value.investingLines.map((l) => ({ ...l, section: 'Investing' })),
    ...statement.value.financingLines.map((l) => ({ ...l, section: 'Financing' }))
  ]
})

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadStatement() {
  if (!selectedFiscalPeriodId.value) {
    statement.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    statement.value = await ledgerBalancesApi.getCashFlowStatement(selectedFiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load the Cash Flow Statement for this Fiscal Period.'
    statement.value = null
  } finally {
    loading.value = false
  }
}

watch(selectedFiscalPeriodId, loadStatement)

onMounted(loadFiscalYears)
</script>

<template>
  <div class="cash-flow-statement">
    <h1>Cash Flow Statement</h1>

    <p class="cash-flow-statement__hint">
      Indirect Method - starts from Net Income and adjusts for classified Operating/Investing/Financing
      movements, computed entirely from already-posted Ledger Balance data
      (docs/specifications/usecases/finance/FinancialReports.md).
    </p>

    <div class="cash-flow-statement__filters">
      <Select
        v-model="selectedFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period" showClear
      />
    </div>

    <p v-if="errorMessage" class="cash-flow-statement__error">{{ errorMessage }}</p>

    <template v-if="selectedFiscalPeriodId && statement">
      <p><strong>Net Income:</strong> {{ statement.netIncome.toFixed(2) }}</p>

      <DataTable :value="rows" :loading="loading" dataKey="accountId">
        <Column field="section" header="Section" />
        <Column field="accountCode" header="Account Code" />
        <Column field="accountName" header="Account Name" />
        <Column field="cashEffect" header="Cash Effect" />

        <template #empty>No classifiable Account movements for this Fiscal Period.</template>
      </DataTable>

      <table class="cash-flow-statement__totals">
        <tbody>
          <tr><td>Total Operating</td><td>{{ statement.totalOperating.toFixed(2) }}</td></tr>
          <tr><td>Total Investing</td><td>{{ statement.totalInvesting.toFixed(2) }}</td></tr>
          <tr><td>Total Financing</td><td>{{ statement.totalFinancing.toFixed(2) }}</td></tr>
          <tr><td>Net Change In Cash</td><td>{{ statement.netChangeInCash.toFixed(2) }}</td></tr>
          <tr><td>Actual Cash Change</td><td>{{ statement.actualCashChange.toFixed(2) }}</td></tr>
          <tr>
            <td>Reconciliation</td>
            <td><Tag :value="statement.isReconciled ? 'Reconciled' : 'Mismatch'" :severity="statement.isReconciled ? 'success' : 'danger'" /></td>
          </tr>
        </tbody>
      </table>
    </template>
    <p v-else class="cash-flow-statement__empty">Select a Fiscal Period to view its Cash Flow Statement.</p>
  </div>
</template>

<style scoped>
.cash-flow-statement__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.cash-flow-statement__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  max-width: 32rem;
}
.cash-flow-statement__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.cash-flow-statement__empty {
  color: var(--p-text-muted-color, #6b7280);
}
.cash-flow-statement__totals {
  margin-top: 1rem;
  border-collapse: collapse;
}
.cash-flow-statement__totals td {
  padding: 0.25rem 1rem 0.25rem 0;
}
</style>
