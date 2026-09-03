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
import Checkbox from 'primevue/checkbox'
import { cashTransactionsApi } from '../api'
import { cashAccountsApi } from '../../cash-accounts/api'
import { accountsApi } from '../../accounts/api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import { CASH_TRANSACTION_STATUSES, CASH_TRANSACTION_TYPES, type CashTransactionDto } from '../types'
import type { CashAccountDto } from '../../cash-accounts/types'
import type { AccountDto } from '../../accounts/types'
import type { FiscalYearDto } from '../../fiscal-years/types'

type CreateKind = 'Receipt' | 'Payment' | 'Transfer' | 'Adjustment'

const auth = useAuthStore()
const router = useRouter()

const transactions = ref<CashTransactionDto[]>([])
const cashAccounts = ref<CashAccountDto[]>([])
const glAccounts = ref<AccountDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterCashAccountId = ref<string | null>(null)
const filterTransactionType = ref<string | null>(null)
const filterStatus = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)
const createKind = ref<CreateKind>('Receipt')

const createForm = reactive({
  transactionNumber: '',
  cashAccountId: '',
  destinationCashAccountId: '',
  amount: 0,
  isIncrease: true,
  transactionDateInput: new Date(),
  fiscalPeriodId: '',
  description: '',
  counterpartAccountId: ''
})

const cashAccountOptions = computed(() => cashAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const glAccountOptions = computed(() => glAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.filter((p) => p.status === 'Open').map((p) => ({ label: `${year.code} - P${p.periodNumber}`, value: p.id }))
  )
)

function cashAccountLabel(id: string): string {
  const option = cashAccountOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function resetCreateForm() {
  createForm.transactionNumber = ''
  createForm.cashAccountId = ''
  createForm.destinationCashAccountId = ''
  createForm.amount = 0
  createForm.isIncrease = true
  createForm.transactionDateInput = new Date()
  createForm.fiscalPeriodId = ''
  createForm.description = ''
  createForm.counterpartAccountId = ''
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

async function load() {
  loading.value = true
  try {
    const result = await cashTransactionsApi.search(1, 100, {
      cashAccountId: filterCashAccountId.value,
      transactionType: filterTransactionType.value,
      status: filterStatus.value
    })
    transactions.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadCashAccounts() {
  const result = await cashAccountsApi.search(1, 500, { status: 'Active' })
  cashAccounts.value = result.items
}

async function loadGlAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  glAccounts.value = result.items.filter((a) => a.isPostingAllowed)
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

function openCreateDialog(kind: CreateKind) {
  createKind.value = kind
  resetCreateForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const transactionDate = toIsoDate(createForm.transactionDateInput)
    if (createKind.value === 'Receipt') {
      await cashTransactionsApi.createReceipt({
        transactionNumber: createForm.transactionNumber,
        cashAccountId: createForm.cashAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    } else if (createKind.value === 'Payment') {
      await cashTransactionsApi.createPayment({
        transactionNumber: createForm.transactionNumber,
        cashAccountId: createForm.cashAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    } else if (createKind.value === 'Transfer') {
      await cashTransactionsApi.createTransfer({
        transactionNumber: createForm.transactionNumber,
        sourceCashAccountId: createForm.cashAccountId,
        destinationCashAccountId: createForm.destinationCashAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description
      })
    } else {
      await cashTransactionsApi.createAdjustment({
        transactionNumber: createForm.transactionNumber,
        cashAccountId: createForm.cashAccountId,
        amount: createForm.amount,
        isIncrease: createForm.isIncrease,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    }
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Cash Transaction. The Transaction Number must be unique, the Cash Account must be Active, the counterpart Account must be Posting Allowed and Active, and the Fiscal Period must be Open.'
  } finally {
    saving.value = false
  }
}

function openDetail(transaction: CashTransactionDto) {
  router.push({ name: 'finance-cash-transaction-detail', params: { id: transaction.id } })
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'PendingApproval':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Reversed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(() => {
  load()
  loadCashAccounts()
  loadGlAccounts()
  loadFiscalYears()
})
</script>

<template>
  <div class="cash-transaction-list">
    <div class="cash-transaction-list__header">
      <h1>Cash Transactions</h1>
      <div v-if="auth.hasPermission('Finance.CashTransaction.Create')" class="cash-transaction-list__actions">
        <Button label="New Receipt" size="small" @click="openCreateDialog('Receipt')" />
        <Button label="New Payment" size="small" @click="openCreateDialog('Payment')" />
        <Button label="New Transfer" size="small" @click="openCreateDialog('Transfer')" />
        <Button label="New Adjustment" size="small" @click="openCreateDialog('Adjustment')" />
      </div>
    </div>

    <p class="cash-transaction-list__hint">
      Cash owns Cash Transactions only - it never updates General Ledger directly. Every Transaction posts
      through Voucher's own existing pipeline once approved (or immediately, for a system-generated Payment/
      Receipt created automatically from an Accounts Payable payment or Accounts Receivable collection).
    </p>

    <div class="cash-transaction-list__filters">
      <Select
        v-model="filterCashAccountId" :options="cashAccountOptions" optionLabel="label" optionValue="value"
        placeholder="All Cash Accounts" showClear @change="load"
      />
      <Select v-model="filterTransactionType" :options="CASH_TRANSACTION_TYPES" placeholder="All Types" showClear @change="load" />
      <Select v-model="filterStatus" :options="CASH_TRANSACTION_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="cash-transaction-list__error">{{ errorMessage }}</p>

    <DataTable :value="transactions" :loading="loading" dataKey="id">
      <Column field="transactionNumber" header="Transaction Number" />
      <Column field="transactionType" header="Type" />
      <Column header="Cash Account">
        <template #body="{ data }">{{ cashAccountLabel(data.cashAccountId) }}</template>
      </Column>
      <Column field="transactionDate" header="Date" />
      <Column field="amount" header="Amount" />
      <Column field="description" header="Description" />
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

    <Dialog v-model:visible="showCreateDialog" :header="`New Cash ${createKind}`" modal :style="{ width: '32rem' }">
      <div class="cash-transaction-list__field">
        <label for="transactionNumber">Transaction Number</label>
        <InputText id="transactionNumber" v-model="createForm.transactionNumber" />
      </div>
      <div class="cash-transaction-list__field">
        <label for="cashAccountId">{{ createKind === 'Transfer' ? 'Source Cash Account' : 'Cash Account' }}</label>
        <Select
          id="cashAccountId" v-model="createForm.cashAccountId" :options="cashAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div v-if="createKind === 'Transfer'" class="cash-transaction-list__field">
        <label for="destinationCashAccountId">Destination Cash Account</label>
        <Select
          id="destinationCashAccountId" v-model="createForm.destinationCashAccountId" :options="cashAccountOptions"
          optionLabel="label" optionValue="value" filter
        />
      </div>
      <div v-if="createKind !== 'Transfer'" class="cash-transaction-list__field">
        <label for="counterpartAccountId">Counterpart GL Account</label>
        <Select
          id="counterpartAccountId" v-model="createForm.counterpartAccountId" :options="glAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div v-if="createKind === 'Adjustment'" class="cash-transaction-list__field cash-transaction-list__field--inline">
        <Checkbox v-model="createForm.isIncrease" inputId="isIncrease" binary />
        <label for="isIncrease">Increases the Cash Account's own balance</label>
      </div>
      <div class="cash-transaction-list__field">
        <label for="amount">Amount</label>
        <InputNumber id="amount" v-model="createForm.amount" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="cash-transaction-list__field">
        <label for="fiscalPeriodId">Fiscal Period</label>
        <Select
          id="fiscalPeriodId" v-model="createForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select an Open Fiscal Period"
        />
      </div>
      <div class="cash-transaction-list__field">
        <label for="transactionDate">Transaction Date</label>
        <DatePicker id="transactionDate" v-model="createForm.transactionDateInput" showIcon />
      </div>
      <div class="cash-transaction-list__field">
        <label for="description">Description</label>
        <InputText id="description" v-model="createForm.description" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.cash-transaction-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.cash-transaction-list__actions {
  display: flex;
  gap: 0.5rem;
}
.cash-transaction-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.cash-transaction-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.cash-transaction-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.cash-transaction-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.cash-transaction-list__field--inline {
  flex-direction: row;
  align-items: center;
  gap: 0.5rem;
}
</style>
