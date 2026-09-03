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
import { bankTransactionsApi } from '../api'
import { bankAccountsApi } from '../../bank-accounts/api'
import { accountsApi } from '../../accounts/api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import { BANK_TRANSACTION_STATUSES, BANK_TRANSACTION_TYPES, type BankTransactionDto } from '../types'
import type { BankAccountDto } from '../../bank-accounts/types'
import type { AccountDto } from '../../accounts/types'
import type { FiscalYearDto } from '../../fiscal-years/types'

type CreateKind = 'Deposit' | 'Withdrawal' | 'Transfer' | 'Fee' | 'Interest'

const auth = useAuthStore()
const router = useRouter()

const transactions = ref<BankTransactionDto[]>([])
const bankAccounts = ref<BankAccountDto[]>([])
const glAccounts = ref<AccountDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterBankAccountId = ref<string | null>(null)
const filterTransactionType = ref<string | null>(null)
const filterStatus = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)
const createKind = ref<CreateKind>('Deposit')

const createForm = reactive({
  transactionNumber: '',
  bankAccountId: '',
  destinationBankAccountId: '',
  amount: 0,
  transactionDateInput: new Date(),
  fiscalPeriodId: '',
  description: '',
  counterpartAccountId: ''
})

const bankAccountOptions = computed(() => bankAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const glAccountOptions = computed(() => glAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.filter((p) => p.status === 'Open').map((p) => ({ label: `${year.code} - P${p.periodNumber}`, value: p.id }))
  )
)

function bankAccountLabel(id: string): string {
  const option = bankAccountOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function resetCreateForm() {
  createForm.transactionNumber = ''
  createForm.bankAccountId = ''
  createForm.destinationBankAccountId = ''
  createForm.amount = 0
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
    const result = await bankTransactionsApi.search(1, 100, {
      bankAccountId: filterBankAccountId.value,
      transactionType: filterTransactionType.value,
      status: filterStatus.value
    })
    transactions.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadBankAccounts() {
  const result = await bankAccountsApi.search(1, 500, { status: 'Active' })
  bankAccounts.value = result.items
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
    if (createKind.value === 'Deposit') {
      await bankTransactionsApi.createDeposit({
        transactionNumber: createForm.transactionNumber,
        bankAccountId: createForm.bankAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    } else if (createKind.value === 'Withdrawal') {
      await bankTransactionsApi.createWithdrawal({
        transactionNumber: createForm.transactionNumber,
        bankAccountId: createForm.bankAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    } else if (createKind.value === 'Transfer') {
      await bankTransactionsApi.createTransfer({
        transactionNumber: createForm.transactionNumber,
        sourceBankAccountId: createForm.bankAccountId,
        destinationBankAccountId: createForm.destinationBankAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description
      })
    } else if (createKind.value === 'Fee') {
      await bankTransactionsApi.createFee({
        transactionNumber: createForm.transactionNumber,
        bankAccountId: createForm.bankAccountId,
        amount: createForm.amount,
        transactionDate,
        fiscalPeriodId: createForm.fiscalPeriodId,
        description: createForm.description,
        counterpartAccountId: createForm.counterpartAccountId
      })
    } else {
      await bankTransactionsApi.createInterest({
        transactionNumber: createForm.transactionNumber,
        bankAccountId: createForm.bankAccountId,
        amount: createForm.amount,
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
      'Failed to create Bank Transaction. The Transaction Number must be unique, the Bank Account must be Active, the counterpart Account must be Posting Allowed and Active, and the Fiscal Period must be Open.'
  } finally {
    saving.value = false
  }
}

function openDetail(transaction: BankTransactionDto) {
  router.push({ name: 'finance-bank-transaction-detail', params: { id: transaction.id } })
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
  loadBankAccounts()
  loadGlAccounts()
  loadFiscalYears()
})
</script>

<template>
  <div class="bank-transaction-list">
    <div class="bank-transaction-list__header">
      <h1>Bank Transactions</h1>
      <div v-if="auth.hasPermission('Finance.BankTransaction.Create')" class="bank-transaction-list__actions">
        <Button label="New Deposit" size="small" @click="openCreateDialog('Deposit')" />
        <Button label="New Withdrawal" size="small" @click="openCreateDialog('Withdrawal')" />
        <Button label="New Transfer" size="small" @click="openCreateDialog('Transfer')" />
        <Button label="New Fee" size="small" @click="openCreateDialog('Fee')" />
        <Button label="New Interest" size="small" @click="openCreateDialog('Interest')" />
      </div>
    </div>

    <p class="bank-transaction-list__hint">
      Bank owns Bank Transactions only - it never updates General Ledger directly. Manual Deposit/Withdrawal/
      Fee/Interest post through Voucher's own existing pipeline once approved; a Transfer between two of this
      Company's own Bank Accounts posts immediately through one shared Voucher, skipping approval entirely.
    </p>

    <div class="bank-transaction-list__filters">
      <Select
        v-model="filterBankAccountId" :options="bankAccountOptions" optionLabel="label" optionValue="value"
        placeholder="All Bank Accounts" showClear @change="load"
      />
      <Select v-model="filterTransactionType" :options="BANK_TRANSACTION_TYPES" placeholder="All Types" showClear @change="load" />
      <Select v-model="filterStatus" :options="BANK_TRANSACTION_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="bank-transaction-list__error">{{ errorMessage }}</p>

    <DataTable :value="transactions" :loading="loading" dataKey="id">
      <Column field="transactionNumber" header="Transaction Number" />
      <Column field="transactionType" header="Type" />
      <Column header="Bank Account">
        <template #body="{ data }">{{ bankAccountLabel(data.bankAccountId) }}</template>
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

    <Dialog v-model:visible="showCreateDialog" :header="`New Bank ${createKind}`" modal :style="{ width: '32rem' }">
      <div class="bank-transaction-list__field">
        <label for="transactionNumber">Transaction Number</label>
        <InputText id="transactionNumber" v-model="createForm.transactionNumber" />
      </div>
      <div class="bank-transaction-list__field">
        <label for="bankAccountId">{{ createKind === 'Transfer' ? 'Source Bank Account' : 'Bank Account' }}</label>
        <Select
          id="bankAccountId" v-model="createForm.bankAccountId" :options="bankAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div v-if="createKind === 'Transfer'" class="bank-transaction-list__field">
        <label for="destinationBankAccountId">Destination Bank Account</label>
        <Select
          id="destinationBankAccountId" v-model="createForm.destinationBankAccountId" :options="bankAccountOptions"
          optionLabel="label" optionValue="value" filter
        />
      </div>
      <div v-if="createKind !== 'Transfer'" class="bank-transaction-list__field">
        <label for="counterpartAccountId">
          {{ createKind === 'Fee' ? 'Bank Charges Expense Account' : createKind === 'Interest' ? 'Interest Income Account' : 'Counterpart GL Account' }}
        </label>
        <Select
          id="counterpartAccountId" v-model="createForm.counterpartAccountId" :options="glAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div class="bank-transaction-list__field">
        <label for="amount">Amount</label>
        <InputNumber id="amount" v-model="createForm.amount" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="bank-transaction-list__field">
        <label for="fiscalPeriodId">Fiscal Period</label>
        <Select
          id="fiscalPeriodId" v-model="createForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select an Open Fiscal Period"
        />
      </div>
      <div class="bank-transaction-list__field">
        <label for="transactionDate">Transaction Date</label>
        <DatePicker id="transactionDate" v-model="createForm.transactionDateInput" showIcon />
      </div>
      <div class="bank-transaction-list__field">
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
.bank-transaction-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.bank-transaction-list__actions {
  display: flex;
  gap: 0.5rem;
  flex-wrap: wrap;
}
.bank-transaction-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.bank-transaction-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.bank-transaction-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.bank-transaction-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
