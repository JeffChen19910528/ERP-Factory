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
import { cashAccountsApi } from '../api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import { CASH_ACCOUNT_STATUSES, CASH_ACCOUNT_TYPES, type CashAccountDto, type CashAccountType, type CreateCashAccountRequest } from '../types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const router = useRouter()

const cashAccounts = ref<CashAccountDto[]>([])
const glAccounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterType = ref<string | null>(null)
const filterStatus = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const createForm = reactive({
  accountCode: '',
  accountName: '',
  cashAccountType: 'Cash' as CashAccountType,
  linkedGlAccountId: '',
  custodian: '',
  openingBalance: 0
})

const glAccountOptions = computed(() => glAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function glAccountLabel(id: string): string {
  const option = glAccountOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function resetCreateForm() {
  createForm.accountCode = ''
  createForm.accountName = ''
  createForm.cashAccountType = 'Cash'
  createForm.linkedGlAccountId = ''
  createForm.custodian = ''
  createForm.openingBalance = 0
}

async function load() {
  loading.value = true
  try {
    const result = await cashAccountsApi.search(1, 100, { cashAccountType: filterType.value, status: filterStatus.value })
    cashAccounts.value = result.items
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
    const request: CreateCashAccountRequest = {
      accountCode: createForm.accountCode,
      accountName: createForm.accountName,
      cashAccountType: createForm.cashAccountType,
      linkedGlAccountId: createForm.linkedGlAccountId,
      custodian: createForm.custodian || null,
      openingBalance: createForm.openingBalance
    }
    await cashAccountsApi.create(request)
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Cash Account. The Account Code must be unique in this Company and the linked GL Account must be Posting Allowed and Active.'
  } finally {
    saving.value = false
  }
}

function openDetail(account: CashAccountDto) {
  router.push({ name: 'finance-cash-account-detail', params: { id: account.id } })
}

async function activate(account: CashAccountDto) {
  await cashAccountsApi.activate(account.id)
  await load()
}

async function deactivate(account: CashAccountDto) {
  await cashAccountsApi.deactivate(account.id)
  await load()
}

async function close(account: CashAccountDto) {
  await cashAccountsApi.close(account.id)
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
  <div class="cash-account-list">
    <div class="cash-account-list__header">
      <h1>Cash Accounts</h1>
      <Button v-if="auth.hasPermission('Finance.CashAccount.Create')" label="New Cash Account" icon="pi pi-plus" @click="openCreateDialog" />
    </div>

    <p class="cash-account-list__hint">
      A Cash Account represents one till, bank account, or Petty Cash fund. It never updates General Ledger directly - every Cash
      Transaction against it posts through Voucher's own existing pipeline via its own linked GL Account.
    </p>

    <div class="cash-account-list__filters">
      <Select v-model="filterType" :options="CASH_ACCOUNT_TYPES" placeholder="All Types" showClear @change="load" />
      <Select v-model="filterStatus" :options="CASH_ACCOUNT_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="cash-account-list__error">{{ errorMessage }}</p>

    <DataTable :value="cashAccounts" :loading="loading" dataKey="id">
      <Column field="accountCode" header="Code" />
      <Column field="accountName" header="Name" />
      <Column field="cashAccountType" header="Type" />
      <Column header="Linked GL Account">
        <template #body="{ data }">{{ glAccountLabel(data.linkedGlAccountId) }}</template>
      </Column>
      <Column field="custodian" header="Custodian">
        <template #body="{ data }">{{ data.custodian ?? '-' }}</template>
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

    <Dialog v-model:visible="showCreateDialog" header="New Cash Account" modal :style="{ width: '32rem' }">
      <div class="cash-account-list__field">
        <label for="accountCode">Account Code</label>
        <InputText id="accountCode" v-model="createForm.accountCode" />
      </div>
      <div class="cash-account-list__field">
        <label for="accountName">Account Name</label>
        <InputText id="accountName" v-model="createForm.accountName" />
      </div>
      <div class="cash-account-list__field">
        <label for="cashAccountType">Type</label>
        <Select id="cashAccountType" v-model="createForm.cashAccountType" :options="CASH_ACCOUNT_TYPES" />
      </div>
      <div class="cash-account-list__field">
        <label for="linkedGlAccountId">Linked GL Account</label>
        <Select
          id="linkedGlAccountId" v-model="createForm.linkedGlAccountId" :options="glAccountOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select a posting-allowed Account"
        />
      </div>
      <div v-if="createForm.cashAccountType === 'PettyCash'" class="cash-account-list__field">
        <label for="custodian">Custodian</label>
        <InputText id="custodian" v-model="createForm.custodian" />
      </div>
      <div class="cash-account-list__field">
        <label for="openingBalance">Opening Balance</label>
        <InputNumber id="openingBalance" v-model="createForm.openingBalance" mode="decimal" :minFractionDigits="2" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.cash-account-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.cash-account-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.cash-account-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.cash-account-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.cash-account-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
