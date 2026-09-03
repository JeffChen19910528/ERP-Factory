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
import { customerInvoicesApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import {
  CUSTOMER_INVOICE_COLLECTION_STATUSES,
  CUSTOMER_INVOICE_STATUSES,
  type CreateCustomerInvoiceRequest,
  type CustomerInvoiceDto,
  type CustomerInvoiceLineRequest
} from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const router = useRouter()

const invoices = ref<CustomerInvoiceDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterCustomerId = ref<string | null>(null)
const filterStatus = ref<string | null>(null)
const filterCollectionStatus = ref<string | null>(null)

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
  invoiceNumber: '',
  customerId: '',
  invoiceRequestId: '',
  receivableAccountId: '',
  fiscalPeriodId: '',
  invoiceDateInput: new Date(),
  dueDateInput: new Date(new Date().setDate(new Date().getDate() + 30)),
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

function periodLabel(id: string): string {
  const option = periodOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

const totalAmount = computed(() => createForm.lines.reduce((sum, line) => sum + (line.amount ?? 0), 0))

function resetCreateForm() {
  createForm.invoiceNumber = ''
  createForm.customerId = ''
  createForm.invoiceRequestId = ''
  createForm.receivableAccountId = ''
  createForm.fiscalPeriodId = ''
  createForm.invoiceDateInput = new Date()
  createForm.dueDateInput = new Date(new Date().setDate(new Date().getDate() + 30))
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
    const result = await customerInvoicesApi.search(1, 100, {
      customerId: filterCustomerId.value,
      status: filterStatus.value,
      collectionStatus: filterCollectionStatus.value
    })
    invoices.value = result.items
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
    const lines: CustomerInvoiceLineRequest[] = createForm.lines.map((line) => ({
      accountId: line.accountId,
      amount: line.amount ?? 0,
      description: line.description || null
    }))
    const request: CreateCustomerInvoiceRequest = {
      invoiceNumber: createForm.invoiceNumber,
      customerId: createForm.customerId,
      invoiceRequestId: createForm.invoiceRequestId || null,
      receivableAccountId: createForm.receivableAccountId,
      fiscalPeriodId: createForm.fiscalPeriodId,
      invoiceDate: toIsoDate(createForm.invoiceDateInput),
      dueDate: toIsoDate(createForm.dueDateInput),
      description: createForm.description,
      lines
    }
    await customerInvoicesApi.create(request)
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Customer Invoice. The Invoice Number must be unique, the Customer must exist and be Active, it requires at least 1 Line with a positive Amount, every Account must be Posting Allowed and Active, and the Fiscal Period must be Open.'
  } finally {
    saving.value = false
  }
}

function openDetail(invoice: CustomerInvoiceDto) {
  router.push({ name: 'finance-customer-invoice-detail', params: { id: invoice.id } })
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

function matchSeverity(matchStatus: string): 'success' | 'warn' | 'secondary' {
  switch (matchStatus) {
    case 'Matched':
      return 'success'
    case 'Variance':
      return 'warn'
    default:
      return 'secondary'
  }
}

onMounted(() => {
  load()
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div class="customer-invoice-list">
    <div class="customer-invoice-list__header">
      <h1>Customer Invoices</h1>
      <Button
        v-if="auth.hasPermission('Finance.CustomerInvoice.Create')"
        label="New Customer Invoice"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="customer-invoice-list__hint">
      A Customer Invoice is created as Draft, then Submitted for approval - which runs Invoice Request
      Matching against Sales' own Invoice Request first. Once Approved, it automatically posts a Voucher
      through Finance's own existing posting pipeline. AR never updates a Ledger Balance directly.
    </p>

    <div class="customer-invoice-list__filters">
      <InputText v-model="filterCustomerId" placeholder="Customer Id" @change="load" />
      <Select v-model="filterStatus" :options="CUSTOMER_INVOICE_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <Select
        v-model="filterCollectionStatus" :options="CUSTOMER_INVOICE_COLLECTION_STATUSES" placeholder="All Collection Statuses"
        showClear @change="load"
      />
    </div>

    <p v-if="errorMessage" class="customer-invoice-list__error">{{ errorMessage }}</p>

    <DataTable :value="invoices" :loading="loading" dataKey="id">
      <Column field="invoiceNumber" header="Invoice Number" />
      <Column field="dueDate" header="Due Date" />
      <Column header="Total / Outstanding">
        <template #body="{ data }">{{ data.totalAmount }} / {{ data.outstandingAmount }}</template>
      </Column>
      <Column header="Match">
        <template #body="{ data }">
          <Tag :value="data.matchStatus" :severity="matchSeverity(data.matchStatus)" />
        </template>
      </Column>
      <Column header="Collection">
        <template #body="{ data }">{{ data.collectionStatus }}</template>
      </Column>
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

    <Dialog v-model:visible="showCreateDialog" header="New Customer Invoice" modal :style="{ width: '52rem' }">
      <div class="customer-invoice-list__row">
        <div class="customer-invoice-list__field">
          <label for="invoiceNumber">Invoice Number</label>
          <InputText id="invoiceNumber" v-model="createForm.invoiceNumber" />
        </div>
        <div class="customer-invoice-list__field">
          <label for="customerId">Customer Id</label>
          <InputText id="customerId" v-model="createForm.customerId" />
        </div>
      </div>
      <div class="customer-invoice-list__field">
        <label for="invoiceRequestId">Invoice Request Id (optional)</label>
        <InputText id="invoiceRequestId" v-model="createForm.invoiceRequestId" />
      </div>
      <div class="customer-invoice-list__row">
        <div class="customer-invoice-list__field">
          <label for="receivableAccountId">Receivable Account</label>
          <Select
            id="receivableAccountId" v-model="createForm.receivableAccountId" :options="accountOptions"
            optionLabel="label" optionValue="value" filter placeholder="Select the AR Control Account"
          />
        </div>
        <div class="customer-invoice-list__field">
          <label for="fiscalPeriodId">Fiscal Period</label>
          <Select
            id="fiscalPeriodId" v-model="createForm.fiscalPeriodId" :options="periodOptions"
            optionLabel="label" optionValue="value" filter placeholder="Select an Open Fiscal Period"
          />
        </div>
      </div>
      <div class="customer-invoice-list__row">
        <div class="customer-invoice-list__field">
          <label for="invoiceDate">Invoice Date</label>
          <DatePicker id="invoiceDate" v-model="createForm.invoiceDateInput" showIcon />
        </div>
        <div class="customer-invoice-list__field">
          <label for="dueDate">Due Date</label>
          <DatePicker id="dueDate" v-model="createForm.dueDateInput" showIcon />
        </div>
      </div>
      <div class="customer-invoice-list__field">
        <label for="description">Description</label>
        <InputText id="description" v-model="createForm.description" />
      </div>

      <h3>Lines</h3>
      <div class="customer-invoice-list__lines">
        <div v-for="(line, index) in createForm.lines" :key="index" class="customer-invoice-list__line-row">
          <Select
            v-model="line.accountId" :options="accountOptions" optionLabel="label" optionValue="value"
            filter placeholder="Revenue Account" class="customer-invoice-list__line-account"
          />
          <InputNumber v-model="line.amount" placeholder="Amount" mode="decimal" :minFractionDigits="2" />
          <InputText v-model="line.description" placeholder="Description (optional)" />
          <Button icon="pi pi-trash" text severity="danger" :disabled="createForm.lines.length <= 1" @click="removeLine(index)" />
        </div>
      </div>
      <Button label="Add Line" icon="pi pi-plus" text size="small" @click="addLine" />

      <div class="customer-invoice-list__totals">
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
.customer-invoice-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.customer-invoice-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.customer-invoice-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.customer-invoice-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.customer-invoice-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.customer-invoice-list__row {
  display: flex;
  gap: 0.75rem;
}
.customer-invoice-list__row .customer-invoice-list__field {
  flex: 1;
}
.customer-invoice-list__lines {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
.customer-invoice-list__line-row {
  display: grid;
  grid-template-columns: 2fr 1fr 1.5fr auto;
  gap: 0.5rem;
  align-items: center;
}
.customer-invoice-list__line-account {
  min-width: 0;
}
.customer-invoice-list__totals {
  display: flex;
  gap: 1.5rem;
  align-items: center;
  margin: 1rem 0 0.25rem;
  font-weight: 600;
}
</style>
