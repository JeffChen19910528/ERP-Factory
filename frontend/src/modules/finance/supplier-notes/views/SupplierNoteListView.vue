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
import { supplierNotesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import {
  SUPPLIER_NOTE_STATUSES,
  SUPPLIER_NOTE_TYPES,
  type CreateSupplierNoteRequest,
  type SupplierNoteDto,
  type SupplierNoteLineRequest,
  type SupplierNoteType
} from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const router = useRouter()

const notes = ref<SupplierNoteDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterNoteType = ref<string | null>(null)
const filterStatus = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

interface LineFormRow {
  accountId: string
  amount: number | null
  description: string
}

function newLineRow(): LineFormRow {
  return { accountId: '', amount: null, description: '' }
}

const createForm = reactive({
  noteNumber: '',
  noteType: 'Credit' as SupplierNoteType,
  supplierInvoiceId: '',
  fiscalPeriodId: '',
  postingDateInput: new Date(),
  description: '',
  lines: [newLineRow()] as LineFormRow[]
})

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods
      .filter((p) => p.status === 'Open')
      .map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

const totalAmount = computed(() => createForm.lines.reduce((sum, line) => sum + (line.amount ?? 0), 0))

function resetCreateForm() {
  createForm.noteNumber = ''
  createForm.noteType = 'Credit'
  createForm.supplierInvoiceId = ''
  createForm.fiscalPeriodId = ''
  createForm.postingDateInput = new Date()
  createForm.description = ''
  createForm.lines = [newLineRow()]
}

function addLine() {
  createForm.lines.push(newLineRow())
}

function removeLine(index: number) {
  if (createForm.lines.length <= 1) return
  createForm.lines.splice(index, 1)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : new Date().toISOString().slice(0, 10)
}

async function load() {
  loading.value = true
  try {
    const result = await supplierNotesApi.search(1, 100, { noteType: filterNoteType.value, status: filterStatus.value })
    notes.value = result.items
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
    const lines: SupplierNoteLineRequest[] = createForm.lines.map((line) => ({
      accountId: line.accountId,
      amount: line.amount ?? 0,
      description: line.description || null
    }))
    const request: CreateSupplierNoteRequest = {
      noteNumber: createForm.noteNumber,
      noteType: createForm.noteType,
      supplierInvoiceId: createForm.supplierInvoiceId,
      fiscalPeriodId: createForm.fiscalPeriodId,
      postingDate: toIsoDate(createForm.postingDateInput),
      description: createForm.description,
      lines
    }
    await supplierNotesApi.create(request)
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Supplier Note. The Note Number must be unique, the Supplier Invoice must be Approved, it requires at least 1 Line with a positive Amount, every Account must be Posting Allowed and Active, and the Fiscal Period must be Open.'
  } finally {
    saving.value = false
  }
}

function openDetail(note: SupplierNoteDto) {
  router.push({ name: 'finance-supplier-note-detail', params: { id: note.id } })
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Approved':
      return 'success'
    case 'PendingApproval':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Cancelled':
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
  <div class="supplier-note-list">
    <div class="supplier-note-list__header">
      <h1>Credit / Debit Notes</h1>
      <Button
        v-if="auth.hasPermission('Finance.SupplierNote.Create')"
        label="New Note"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="supplier-note-list__hint">
      A Credit Note reduces the payable (Debit the Payable Account, Credit each Line); a Debit Note
      increases it - structural mirror images. Both must reference an Approved Supplier Invoice.
    </p>

    <div class="supplier-note-list__filters">
      <Select v-model="filterNoteType" :options="SUPPLIER_NOTE_TYPES" placeholder="All Types" showClear @change="load" />
      <Select v-model="filterStatus" :options="SUPPLIER_NOTE_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="supplier-note-list__error">{{ errorMessage }}</p>

    <DataTable :value="notes" :loading="loading" dataKey="id">
      <Column field="noteNumber" header="Note Number" />
      <Column field="noteType" header="Type" />
      <Column field="postingDate" header="Posting Date" />
      <Column field="totalAmount" header="Total Amount" />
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

    <Dialog v-model:visible="showCreateDialog" header="New Credit / Debit Note" modal :style="{ width: '52rem' }">
      <div class="supplier-note-list__row">
        <div class="supplier-note-list__field">
          <label for="noteNumber">Note Number</label>
          <InputText id="noteNumber" v-model="createForm.noteNumber" />
        </div>
        <div class="supplier-note-list__field">
          <label for="noteType">Note Type</label>
          <Select id="noteType" v-model="createForm.noteType" :options="SUPPLIER_NOTE_TYPES" />
        </div>
      </div>
      <div class="supplier-note-list__field">
        <label for="supplierInvoiceId">Supplier Invoice Id</label>
        <InputText id="supplierInvoiceId" v-model="createForm.supplierInvoiceId" />
      </div>
      <div class="supplier-note-list__row">
        <div class="supplier-note-list__field">
          <label for="fiscalPeriodId">Fiscal Period</label>
          <Select
            id="fiscalPeriodId" v-model="createForm.fiscalPeriodId" :options="periodOptions"
            optionLabel="label" optionValue="value" filter placeholder="Select an Open Fiscal Period"
          />
        </div>
        <div class="supplier-note-list__field">
          <label for="postingDate">Posting Date</label>
          <DatePicker id="postingDate" v-model="createForm.postingDateInput" showIcon />
        </div>
      </div>
      <div class="supplier-note-list__field">
        <label for="description">Description</label>
        <InputText id="description" v-model="createForm.description" />
      </div>

      <h3>Lines</h3>
      <div class="supplier-note-list__lines">
        <div v-for="(line, index) in createForm.lines" :key="index" class="supplier-note-list__line-row">
          <Select
            v-model="line.accountId" :options="accountOptions" optionLabel="label" optionValue="value"
            filter placeholder="Account" class="supplier-note-list__line-account"
          />
          <InputNumber v-model="line.amount" placeholder="Amount" mode="decimal" :minFractionDigits="2" />
          <InputText v-model="line.description" placeholder="Description (optional)" />
          <Button icon="pi pi-trash" text severity="danger" :disabled="createForm.lines.length <= 1" @click="removeLine(index)" />
        </div>
      </div>
      <Button label="Add Line" icon="pi pi-plus" text size="small" @click="addLine" />

      <div class="supplier-note-list__totals">
        <span>Total Amount: {{ totalAmount.toFixed(2) }}</span>
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.supplier-note-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.supplier-note-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.supplier-note-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.supplier-note-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.supplier-note-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.supplier-note-list__row {
  display: flex;
  gap: 0.75rem;
}
.supplier-note-list__row .supplier-note-list__field {
  flex: 1;
}
.supplier-note-list__lines {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
.supplier-note-list__line-row {
  display: grid;
  grid-template-columns: 2fr 1fr 1.5fr auto;
  gap: 0.5rem;
  align-items: center;
}
.supplier-note-list__line-account {
  min-width: 0;
}
.supplier-note-list__totals {
  display: flex;
  gap: 1.5rem;
  align-items: center;
  margin: 1rem 0 0.25rem;
  font-weight: 600;
}
</style>
