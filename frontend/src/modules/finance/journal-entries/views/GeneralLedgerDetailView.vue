<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import Select from 'primevue/select'
import { journalEntriesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import type { GeneralLedgerDetailDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const selectedFiscalPeriodId = ref<string | null>(null)
const selectedAccountId = ref<string | null>(null)
const detail = ref<GeneralLedgerDetailDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const result = await accountsApi.search(1, 500)
  accounts.value = result.items
}

async function loadDetail() {
  if (!selectedFiscalPeriodId.value || !selectedAccountId.value) {
    detail.value = null
    return
  }
  loading.value = true
  errorMessage.value = null
  try {
    detail.value = await journalEntriesApi.getGeneralLedgerDetail(selectedAccountId.value, selectedFiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load General Ledger Detail for this Account/Fiscal Period.'
    detail.value = null
  } finally {
    loading.value = false
  }
}

watch([selectedFiscalPeriodId, selectedAccountId], loadDetail)

onMounted(() => {
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div class="general-ledger-detail">
    <h1>General Ledger Detail</h1>

    <p class="general-ledger-detail__hint">
      One Account's own transaction-level detail across one Fiscal Period, with a running balance - the
      Account Statement report neither Trial Balance (Account-level totals only) nor Journal Register (all
      Accounts on one entry, not one Account across many) provides
      (docs/specifications/usecases/finance/FinancialReports.md).
    </p>

    <div class="general-ledger-detail__filters">
      <Select
        v-model="selectedAccountId" :options="accountOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select an Account" showClear
      />
      <Select
        v-model="selectedFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period" showClear
      />
    </div>

    <p v-if="errorMessage" class="general-ledger-detail__error">{{ errorMessage }}</p>

    <template v-if="selectedFiscalPeriodId && selectedAccountId">
      <p v-if="detail"><strong>Opening Balance:</strong> {{ detail.openingBalance.toFixed(2) }}</p>

      <DataTable :value="detail?.rows ?? []" :loading="loading" dataKey="journalEntryId">
        <Column field="postingDate" header="Posting Date" />
        <Column field="journalType" header="Journal Type" />
        <Column field="description" header="Description" />
        <Column field="debitAmount" header="Debit" />
        <Column field="creditAmount" header="Credit" />
        <Column field="runningBalance" header="Running Balance" />

        <template #empty>No activity for this Account in this Fiscal Period.</template>

        <ColumnGroup v-if="detail" type="footer">
          <Row>
            <Column footer="Closing Balance" :colspan="4" footerStyle="text-align:right; font-weight:600" />
            <Column :footer="detail.closingBalance.toFixed(2)" footerStyle="font-weight:600" />
          </Row>
        </ColumnGroup>
      </DataTable>
    </template>
    <p v-else class="general-ledger-detail__empty">Select an Account and a Fiscal Period to view its detail.</p>
  </div>
</template>

<style scoped>
.general-ledger-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.general-ledger-detail__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  max-width: 40rem;
}
.general-ledger-detail__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.general-ledger-detail__empty {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
