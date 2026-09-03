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
import { bankAccountsApi } from '../api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import { BANK_ACCOUNT_STATUSES, type BankAccountDto, type CreateBankAccountRequest } from '../types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const router = useRouter()

const bankAccounts = ref<BankAccountDto[]>([])
const glAccounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterStatus = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const createForm = reactive({
  accountCode: '',
  accountName: '',
  bankName: '',
  branchName: '',
  accountNumber: '',
  iban: '',
  swiftCode: '',
  linkedGlAccountId: '',
  openingBalance: 0,
  openingBalanceDateInput: new Date()
})

const glAccountOptions = computed(() => glAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function glAccountLabel(id: string): string {
  const option = glAccountOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

function resetCreateForm() {
  createForm.accountCode = ''
  createForm.accountName = ''
  createForm.bankName = ''
  createForm.branchName = ''
  createForm.accountNumber = ''
  createForm.iban = ''
  createForm.swiftCode = ''
  createForm.linkedGlAccountId = ''
  createForm.openingBalance = 0
  createForm.openingBalanceDateInput = new Date()
}

async function load() {
  loading.value = true
  try {
    const result = await bankAccountsApi.search(1, 100, { status: filterStatus.value })
    bankAccounts.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadGlAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  glAccounts.value = result.items.filter((a) => a.isPostingAllowed)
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
    const request: CreateBankAccountRequest = {
      accountCode: createForm.accountCode,
      accountName: createForm.accountName,
      bankName: createForm.bankName,
      branchName: createForm.branchName || null,
      accountNumber: createForm.accountNumber,
      iban: createForm.iban || null,
      swiftCode: createForm.swiftCode || null,
      linkedGlAccountId: createForm.linkedGlAccountId,
      openingBalance: createForm.openingBalance,
      openingBalanceDate: toIsoDate(createForm.openingBalanceDateInput)
    }
    await bankAccountsApi.create(request)
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Bank Account. The Account Code must be unique in this Company and the linked GL Account must be Posting Allowed and Active.'
  } finally {
    saving.value = false
  }
}

function openDetail(account: BankAccountDto) {
  router.push({ name: 'finance-bank-account-detail', params: { id: account.id } })
}

async function activate(account: BankAccountDto) {
  await bankAccountsApi.activate(account.id)
  await load()
}

async function deactivate(account: BankAccountDto) {
  await bankAccountsApi.deactivate(account.id)
  await load()
}

async function close(account: BankAccountDto) {
  await bankAccountsApi.close(account.id)
  await load()
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Inactive':
      return 'warn'
    case 'Closed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(() => {
  load()
  loadGlAccounts()
})
</script>

<template>
  <div class="bank-account-list">
    <div class="bank-account-list__header">
      <h1>Bank Accounts</h1>
      <Button v-if="auth.hasPermission('Finance.BankAccount.Create')" label="New Bank Account" icon="pi pi-plus" @click="openCreateDialog" />
    </div>

    <p class="bank-account-list__hint">
      A Bank Account is a distinct aggregate from any Cash Account of type Bank - it never updates General
      Ledger directly. Every Bank Transaction against it posts through Voucher's own existing pipeline via its
      own linked GL Account. The Account Number shown below is always masked by the backend.
    </p>

    <div class="bank-account-list__filters">
      <Select v-model="filterStatus" :options="BANK_ACCOUNT_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="bank-account-list__error">{{ errorMessage }}</p>

    <DataTable :value="bankAccounts" :loading="loading" dataKey="id">
      <Column field="accountCode" header="Code" />
      <Column field="accountName" header="Name" />
      <Column field="bankName" header="Bank" />
      <Column field="accountNumber" header="Account Number" />
      <Column header="Linked GL Account">
        <template #body="{ data }">{{ glAccountLabel(data.linkedGlAccountId) }}</template>
      </Column>
      <Column field="openingBalance" header="Opening Balance" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
          <Button v-if="data.status === 'Inactive'" label="Activate" size="small" text @click="activate(data)" />
          <Button v-if="data.status === 'Active'" label="Deactivate" size="small" text @click="deactivate(data)" />
          <Button v-if="data.status !== 'Closed'" label="Close" size="small" text severity="danger" @click="close(data)" />
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Bank Account" modal :style="{ width: '32rem' }">
      <div class="bank-account-list__field">
        <label for="accountCode">Account Code</label>
        <InputText id="accountCode" v-model="createForm.accountCode" />
      </div>
      <div class="bank-account-list__field">
        <label for="accountName">Account Name</label>
        <InputText id="accountName" v-model="createForm.accountName" />
      </div>
      <div class="bank-account-list__field">
        <label for="bankName">Bank Name</label>
        <InputText id="bankName" v-model="createForm.bankName" />
      </div>
      <div class="bank-account-list__field">
        <label for="branchName">Branch Name</label>
        <InputText id="branchName" v-model="createForm.branchName" />
      </div>
      <div class="bank-account-list__field">
        <label for="accountNumber">Account Number</label>
        <InputText id="accountNumber" v-model="createForm.accountNumber" />
      </div>
      <div class="bank-account-list__field">
        <label for="iban">IBAN</label>
        <InputText id="iban" v-model="createForm.iban" />
      </div>
      <div class="bank-account-list__field">
        <label for="swiftCode">SWIFT Code</label>
        <InputText id="swiftCode" v-model="createForm.swiftCode" />
      </div>
      <div class="bank-account-list__field">
        <label for="linkedGlAccountId">Linked GL Account</label>
        <Select
          id="linkedGlAccountId" v-model="createForm.linkedGlAccountId" :options="glAccountOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select a posting-allowed Account"
        />
      </div>
      <div class="bank-account-list__field">
        <label for="openingBalance">Opening Balance</label>
        <InputNumber id="openingBalance" v-model="createForm.openingBalance" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="bank-account-list__field">
        <label for="openingBalanceDate">Opening Balance Date</label>
        <DatePicker id="openingBalanceDate" v-model="createForm.openingBalanceDateInput" showIcon />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.bank-account-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.bank-account-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.bank-account-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.bank-account-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.bank-account-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
