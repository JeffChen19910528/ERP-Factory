<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import Tag from 'primevue/tag'
import { journalEntriesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { JOURNAL_ENTRY_STATUSES, JOURNAL_ENTRY_TYPES, type JournalRegisterDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const register = ref<JournalRegisterDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterFiscalPeriodId = ref<string | null>(null)
const filterDateFrom = ref<Date | null>(null)
const filterDateTo = ref<Date | null>(null)
const filterJournalType = ref<string | null>(null)
const filterStatus = ref<string | null>(null)
const filterAccountId = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

const isBalanced = computed(() => !!register.value && register.value.totalDebit === register.value.totalCredit)

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const result = await accountsApi.search(1, 500)
  accounts.value = result.items
}

async function loadRegister() {
  loading.value = true
  errorMessage.value = null
  try {
    register.value = await journalEntriesApi.getRegister({
      fiscalPeriodId: filterFiscalPeriodId.value,
      dateFrom: toIsoDate(filterDateFrom.value),
      dateTo: toIsoDate(filterDateTo.value),
      journalType: filterJournalType.value,
      status: filterStatus.value,
      accountId: filterAccountId.value
    })
  } catch {
    errorMessage.value = 'Failed to load the Journal Register.'
    register.value = null
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadFiscalYears()
  loadAccounts()
  loadRegister()
})
</script>

<template>
  <div class="journal-register">
    <h1>Journal Register</h1>

    <p class="journal-register__hint">
      Every Journal Entry matching the filters below, with Debit/Credit/Count totals summed across the full
      filtered set - not just the visible rows (docs/specifications/usecases/finance/Journal.md).
    </p>

    <div class="journal-register__filters">
      <Select
        v-model="filterFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="All Fiscal Periods" showClear @change="loadRegister"
      />
      <DatePicker v-model="filterDateFrom" placeholder="Date From" showIcon showButtonBar @date-select="loadRegister" @clear-click="loadRegister" />
      <DatePicker v-model="filterDateTo" placeholder="Date To" showIcon showButtonBar @date-select="loadRegister" @clear-click="loadRegister" />
      <Select v-model="filterJournalType" :options="JOURNAL_ENTRY_TYPES" placeholder="All Journal Types" showClear @change="loadRegister" />
      <Select v-model="filterStatus" :options="JOURNAL_ENTRY_STATUSES" placeholder="All Statuses" showClear @change="loadRegister" />
      <Select
        v-model="filterAccountId" :options="accountOptions" optionLabel="label" optionValue="value"
        filter placeholder="All Accounts" showClear @change="loadRegister"
      />
    </div>

    <p v-if="errorMessage" class="journal-register__error">{{ errorMessage }}</p>

    <DataTable :value="register?.rows ?? []" :loading="loading" dataKey="id">
      <Column field="postingDate" header="Posting Date" />
      <Column field="description" header="Description" />
      <Column field="journalType" header="Journal Type" />
      <Column field="status" header="Status" />
      <Column field="totalDebit" header="Debit" />
      <Column field="totalCredit" header="Credit" />

      <template #empty>No Journal Entries match these filters.</template>

      <ColumnGroup v-if="register" type="footer">
        <Row>
          <Column footer="Total" :colspan="2" footerStyle="text-align:right; font-weight:600" />
          <Column :footer="`${register.count} entries`" footerStyle="font-weight:600" />
          <Column>
            <template #footer>
              <Tag :value="isBalanced ? 'Balanced' : 'Mismatch'" :severity="isBalanced ? 'success' : 'danger'" />
            </template>
          </Column>
          <Column :footer="register.totalDebit.toFixed(2)" footerStyle="font-weight:600" />
          <Column :footer="register.totalCredit.toFixed(2)" footerStyle="font-weight:600" />
        </Row>
      </ColumnGroup>
    </DataTable>
  </div>
</template>

<style scoped>
.journal-register__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.journal-register__filters {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.journal-register__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
</style>
