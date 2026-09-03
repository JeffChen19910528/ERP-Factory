<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import { journalEntriesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import {
  CREATABLE_JOURNAL_ENTRY_TYPES,
  JOURNAL_ENTRY_STATUSES,
  JOURNAL_ENTRY_TYPES,
  type CreateJournalEntryRequest,
  type JournalEntryDto,
  type JournalEntryLineRequest,
  type JournalEntryType
} from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const router = useRouter()

const journalEntries = ref<JournalEntryDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterFiscalPeriodId = ref<string | null>(null)
const filterStatus = ref<string | null>(null)
const filterJournalType = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

interface LineFormRow {
  accountId: string
  debitAmount: number | null
  creditAmount: number | null
  currencyId: string
  description: string
}

function newLineRow(): LineFormRow {
  return { accountId: '', debitAmount: null, creditAmount: null, currencyId: '', description: '' }
}

const createForm = reactive({
  fiscalPeriodId: '',
  postingDateInput: new Date(),
  description: '',
  sourceReferenceType: '',
  sourceReferenceId: '',
  journalType: 'General' as JournalEntryType,
  lines: [newLineRow(), newLineRow()] as LineFormRow[]
})

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods
      .filter((p) => p.status === 'Open')
      .map((p) => ({
        label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`,
        value: p.id
      }))
  )
)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function accountLabel(id: string): string {
  const account = accounts.value.find((a) => a.id === id)
  return account ? `${account.accountCode} - ${account.accountName}` : id
}

function periodLabel(id: string): string {
  const option = periodOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

const totalDebit = computed(() => createForm.lines.reduce((sum, line) => sum + (line.debitAmount ?? 0), 0))
const totalCredit = computed(() => createForm.lines.reduce((sum, line) => sum + (line.creditAmount ?? 0), 0))
const isBalanced = computed(() => createForm.lines.length >= 2 && totalDebit.value === totalCredit.value && totalDebit.value > 0)

function resetCreateForm() {
  createForm.fiscalPeriodId = ''
  createForm.postingDateInput = new Date()
  createForm.description = ''
  createForm.sourceReferenceType = ''
  createForm.sourceReferenceId = ''
  createForm.journalType = 'General'
  createForm.lines = [newLineRow(), newLineRow()]
}

function addLine() {
  createForm.lines.push(newLineRow())
}

function removeLine(index: number) {
  if (createForm.lines.length <= 2) return
  createForm.lines.splice(index, 1)
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function load() {
  loading.value = true
  try {
    const result = await journalEntriesApi.search(1, 100, {
      fiscalPeriodId: filterFiscalPeriodId.value,
      status: filterStatus.value,
      journalType: filterJournalType.value
    })
    journalEntries.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  accounts.value = result.items.filter((a) => a.isPostingAllowed)
}

function openCreateDialog() {
  resetCreateForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const lines: JournalEntryLineRequest[] = createForm.lines.map((line) => ({
      accountId: line.accountId,
      debitAmount: line.debitAmount ?? 0,
      creditAmount: line.creditAmount ?? 0,
      currencyId: line.currencyId || null,
      description: line.description || null
    }))
    const request: CreateJournalEntryRequest = {
      fiscalPeriodId: createForm.fiscalPeriodId,
      postingDate: toIsoDate(createForm.postingDateInput) ?? todayIso(),
      description: createForm.description,
      sourceReferenceType: createForm.sourceReferenceType || null,
      sourceReferenceId: createForm.sourceReferenceId || null,
      lines,
      journalType: createForm.journalType
    }
    await journalEntriesApi.create(request)
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Journal Entry. It requires at least 2 Lines, each exactly one of Debit/Credit positive, every Account must be Posting Allowed and Active, the Fiscal Period must be Open, and total Debit must equal total Credit.'
  } finally {
    saving.value = false
  }
}

function openDetail(entry: JournalEntryDto) {
  router.push({ name: 'finance-journal-entry-detail', params: { id: entry.id } })
}

function statusSeverity(status: string): 'success' | 'info' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'Reversed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(() => {
  load()
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div class="journal-entry-list">
    <div class="journal-entry-list__header">
      <h1>Journal Entries</h1>
      <Button
        v-if="auth.hasPermission('Finance.JournalEntry.Create')"
        label="New Journal Entry"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="journal-entry-list__hint">
      Manual Journal Entries are Created as Draft, then Posted (which updates Ledger Balances) or Reversed
      (which creates a new, separate Posted entry with every Debit/Credit swapped). Automatic entries
      triggered by Inventory events use the exact same command path.
    </p>

    <div class="journal-entry-list__filters">
      <Select
        v-model="filterFiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        placeholder="All Fiscal Periods" showClear @change="load"
      />
      <Select v-model="filterStatus" :options="JOURNAL_ENTRY_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <Select v-model="filterJournalType" :options="JOURNAL_ENTRY_TYPES" placeholder="All Journal Types" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="journal-entry-list__error">{{ errorMessage }}</p>

    <DataTable :value="journalEntries" :loading="loading" dataKey="id">
      <Column field="postingDate" header="Posting Date" />
      <Column header="Fiscal Period">
        <template #body="{ data }">{{ periodLabel(data.fiscalPeriodId) }}</template>
      </Column>
      <Column field="description" header="Description" />
      <Column header="Source Reference">
        <template #body="{ data }">{{ data.sourceReferenceType ? `${data.sourceReferenceType} / ${data.sourceReferenceId}` : '-' }}</template>
      </Column>
      <Column header="Debit / Credit">
        <template #body="{ data }">{{ data.totalDebit }} / {{ data.totalCredit }}</template>
      </Column>
      <Column field="journalType" header="Journal Type" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Journal Entry" modal :style="{ width: '52rem' }">
      <div class="journal-entry-list__row">
        <div class="journal-entry-list__field">
          <label for="fiscalPeriodId">Fiscal Period</label>
          <Select
            id="fiscalPeriodId" v-model="createForm.fiscalPeriodId" :options="periodOptions"
            optionLabel="label" optionValue="value" filter placeholder="Select an Open Fiscal Period"
          />
        </div>
        <div class="journal-entry-list__field">
          <label for="postingDate">Posting Date</label>
          <DatePicker id="postingDate" v-model="createForm.postingDateInput" showIcon />
        </div>
      </div>
      <div class="journal-entry-list__field">
        <label for="description">Description</label>
        <InputText id="description" v-model="createForm.description" />
      </div>
      <div class="journal-entry-list__row">
        <div class="journal-entry-list__field">
          <label for="journalType">Journal Type</label>
          <Select id="journalType" v-model="createForm.journalType" :options="CREATABLE_JOURNAL_ENTRY_TYPES" />
        </div>
      </div>
      <div class="journal-entry-list__row">
        <div class="journal-entry-list__field">
          <label for="sourceReferenceType">Source Reference Type (optional)</label>
          <InputText id="sourceReferenceType" v-model="createForm.sourceReferenceType" />
        </div>
        <div class="journal-entry-list__field">
          <label for="sourceReferenceId">Source Reference Id (optional)</label>
          <InputText id="sourceReferenceId" v-model="createForm.sourceReferenceId" />
        </div>
      </div>

      <h3>Lines</h3>
      <div class="journal-entry-list__lines">
        <div v-for="(line, index) in createForm.lines" :key="index" class="journal-entry-list__line-row">
          <Select
            v-model="line.accountId" :options="accountOptions" optionLabel="label" optionValue="value"
            filter placeholder="Account" class="journal-entry-list__line-account"
          />
          <InputNumber v-model="line.debitAmount" placeholder="Debit" mode="decimal" :minFractionDigits="2" />
          <InputNumber v-model="line.creditAmount" placeholder="Credit" mode="decimal" :minFractionDigits="2" />
          <InputText v-model="line.currencyId" placeholder="Currency Id (optional)" />
          <InputText v-model="line.description" placeholder="Description (optional)" />
          <Button
            icon="pi pi-trash" text severity="danger" :disabled="createForm.lines.length <= 2"
            @click="removeLine(index)"
          />
        </div>
      </div>
      <Button label="Add Line" icon="pi pi-plus" text size="small" @click="addLine" />

      <div class="journal-entry-list__totals">
        <span>Total Debit: {{ totalDebit.toFixed(2) }}</span>
        <span>Total Credit: {{ totalCredit.toFixed(2) }}</span>
        <Tag :value="isBalanced ? 'Balanced' : 'Not Balanced'" :severity="isBalanced ? 'success' : 'danger'" />
      </div>
      <p class="journal-entry-list__hint">
        This balance check is a client-side UX aid only - the backend remains the authority
        (<code>JOURNAL_ENTRY_NOT_BALANCED</code>).
      </p>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.journal-entry-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.journal-entry-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.journal-entry-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.journal-entry-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.journal-entry-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.journal-entry-list__row {
  display: flex;
  gap: 0.75rem;
}
.journal-entry-list__row .journal-entry-list__field {
  flex: 1;
}
.journal-entry-list__lines {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
.journal-entry-list__line-row {
  display: grid;
  grid-template-columns: 2fr 1fr 1fr 1fr 1.5fr auto;
  gap: 0.5rem;
  align-items: center;
}
.journal-entry-list__line-account {
  min-width: 0;
}
.journal-entry-list__totals {
  display: flex;
  gap: 1.5rem;
  align-items: center;
  margin: 1rem 0 0.25rem;
  font-weight: 600;
}
</style>
