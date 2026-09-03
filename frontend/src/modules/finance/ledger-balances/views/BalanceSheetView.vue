<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import Select from 'primevue/select'
import Tag from 'primevue/tag'
import { ledgerBalancesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { BalanceSheetDto, BalanceSheetLineDto } from '../types'

const fiscalYears = ref<FiscalYearDto[]>([])
const selectedFiscalPeriodId = ref<string | null>(null)
const balanceSheet = ref<BalanceSheetDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({
      label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate}) [${p.status}]`,
      value: p.id
    }))
  )
)

interface Row2 extends BalanceSheetLineDto {
  section: string
}

const rows = computed<Row2[]>(() => {
  if (!balanceSheet.value) return []
  return [
    ...balanceSheet.value.assetLines.map((l) => ({ ...l, section: 'Asset' })),
    ...balanceSheet.value.liabilityLines.map((l) => ({ ...l, section: 'Liability' })),
    ...balanceSheet.value.equityLines.map((l) => ({ ...l, section: 'Equity' }))
  ]
})

const isBalanced = computed(() => !!balanceSheet.value && balanceSheet.value.totalAssets === balanceSheet.value.totalLiabilities + balanceSheet.value.totalEquity)

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadBalanceSheet() {
  if (!selectedFiscalPeriodId.value) {
    balanceSheet.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    balanceSheet.value = await ledgerBalancesApi.getBalanceSheet(selectedFiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load the Balance Sheet for this Fiscal Period.'
    balanceSheet.value = null
  } finally {
    loading.value = false
  }
}

watch(selectedFiscalPeriodId, loadBalanceSheet)

onMounted(loadFiscalYears)
</script>

<template>
  <div class="balance-sheet">
    <h1>Balance Sheet</h1>

    <p class="balance-sheet__hint">
      A point-in-time snapshot as of one Fiscal Period - every Asset/Liability/Equity Account's own most
      recent existing ClosingBalance at or before the Period, carried forward even with no current-Period
      activity (docs/specifications/usecases/finance/FinancialReports.md).
    </p>

    <div class="balance-sheet__filters">
      <Select
        v-model="selectedFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period" showClear
      />
    </div>

    <p v-if="errorMessage" class="balance-sheet__error">{{ errorMessage }}</p>

    <template v-if="selectedFiscalPeriodId">
      <DataTable :value="rows" :loading="loading" dataKey="accountId">
        <Column field="section" header="Section" />
        <Column field="accountCode" header="Account Code" />
        <Column field="accountName" header="Account Name" />
        <Column field="closingBalance" header="Balance" />

        <template #empty>No Ledger Balance rows exist for this Fiscal Period yet.</template>

        <ColumnGroup v-if="balanceSheet" type="footer">
          <Row>
            <Column footer="Total Assets" :colspan="3" footerStyle="text-align:right; font-weight:600" />
            <Column :footer="balanceSheet.totalAssets.toFixed(2)" footerStyle="font-weight:600" />
          </Row>
          <Row>
            <Column footer="Total Liabilities + Equity" :colspan="3" footerStyle="text-align:right; font-weight:600" />
            <Column :footer="(balanceSheet.totalLiabilities + balanceSheet.totalEquity).toFixed(2)" footerStyle="font-weight:600" />
          </Row>
          <Row>
            <Column :colspan="3" />
            <Column>
              <template #footer>
                <Tag :value="isBalanced ? 'Balanced' : 'Mismatch'" :severity="isBalanced ? 'success' : 'danger'" />
              </template>
            </Column>
          </Row>
        </ColumnGroup>
      </DataTable>
    </template>
    <p v-else class="balance-sheet__empty">Select a Fiscal Period to view its Balance Sheet.</p>
  </div>
</template>

<style scoped>
.balance-sheet__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.balance-sheet__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  max-width: 32rem;
}
.balance-sheet__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.balance-sheet__empty {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
