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
import type { TrialBalanceDto } from '../types'

const fiscalYears = ref<FiscalYearDto[]>([])
const selectedFiscalPeriodId = ref<string | null>(null)
const trialBalance = ref<TrialBalanceDto | null>(null)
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

const isBalanced = computed(() => !!trialBalance.value && trialBalance.value.totalDebit === trialBalance.value.totalCredit)

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadTrialBalance() {
  if (!selectedFiscalPeriodId.value) {
    trialBalance.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    trialBalance.value = await ledgerBalancesApi.getTrialBalance(selectedFiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load the Trial Balance for this Fiscal Period.'
    trialBalance.value = null
  } finally {
    loading.value = false
  }
}

watch(selectedFiscalPeriodId, loadTrialBalance)

onMounted(loadFiscalYears)
</script>

<template>
  <div class="trial-balance">
    <h1>Trial Balance</h1>

    <p class="trial-balance__hint">
      A computed read over Ledger Balance joined with Account, for one Fiscal Period. The footer asserts
      <code>sum(Debit totals) == sum(Credit totals)</code> across every row - the platform-visible proof the
      double-entry invariant held across every posting to date, not just within one entry.
    </p>

    <div class="trial-balance__filters">
      <Select
        v-model="selectedFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period" showClear
      />
    </div>

    <p v-if="errorMessage" class="trial-balance__error">{{ errorMessage }}</p>

    <template v-if="selectedFiscalPeriodId">
      <DataTable :value="trialBalance?.rows ?? []" :loading="loading" dataKey="accountId">
        <Column field="accountCode" header="Account Code" />
        <Column field="accountName" header="Account Name" />
        <Column field="accountGroup" header="Group" />
        <Column field="periodDebitTotal" header="Debit Total" />
        <Column field="periodCreditTotal" header="Credit Total" />
        <Column field="closingBalance" header="Balance" />

        <template #empty>No Ledger Balance rows exist for this Fiscal Period yet.</template>

        <ColumnGroup v-if="trialBalance" type="footer">
          <Row>
            <Column footer="Total" :colspan="3" footerStyle="text-align:right; font-weight:600" />
            <Column :footer="trialBalance.totalDebit.toFixed(2)" footerStyle="font-weight:600" />
            <Column :footer="trialBalance.totalCredit.toFixed(2)" footerStyle="font-weight:600" />
            <Column>
              <template #footer>
                <Tag :value="isBalanced ? 'OK' : 'Mismatch'" :severity="isBalanced ? 'success' : 'danger'" />
              </template>
            </Column>
          </Row>
        </ColumnGroup>
      </DataTable>
    </template>
    <p v-else class="trial-balance__empty">Select a Fiscal Period to view its Trial Balance.</p>
  </div>
</template>

<style scoped>
.trial-balance__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.trial-balance__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  max-width: 32rem;
}
.trial-balance__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.trial-balance__empty {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
