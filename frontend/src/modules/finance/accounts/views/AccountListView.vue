<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Checkbox from 'primevue/checkbox'
import DatePicker from 'primevue/datepicker'
import { accountsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import {
  ACCOUNT_CATEGORIES_BY_GROUP,
  ACCOUNT_GROUPS,
  ACCOUNT_STATUSES,
  ACCOUNT_TYPES_BY_CATEGORY,
  type AccountCategory,
  type AccountDto,
  type AccountGroup,
  type AccountStatus,
  type AccountType,
  type CreateAccountRequest,
  type UpdateAccountRequest
} from '../types'

const auth = useAuthStore()
const accounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const filterGroup = ref<AccountGroup | null>(null)
const filterStatus = ref<AccountStatus | null>(null)

const showCreateDialog = ref(false)
const showUpdateDialog = ref(false)
const showReparentDialog = ref(false)
const saving = ref(false)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

const createForm = reactive<CreateAccountRequest & { effectiveDateInput: Date | null }>({
  accountCode: '',
  accountName: '',
  accountGroup: 'Asset',
  accountCategory: 'CurrentAsset',
  accountType: 'Cash',
  parentAccountId: null,
  isPostingAllowed: true,
  currencyId: null,
  effectiveDate: todayIso(),
  effectiveDateInput: new Date(),
  remark: ''
})

const createAccountCategoryOptions = computed<AccountCategory[]>(() => ACCOUNT_CATEGORIES_BY_GROUP[createForm.accountGroup])
const createAccountTypeOptions = computed<AccountType[]>(() => ACCOUNT_TYPES_BY_CATEGORY[createForm.accountCategory])

function onCreateGroupChange() {
  if (!createAccountCategoryOptions.value.includes(createForm.accountCategory)) {
    createForm.accountCategory = createAccountCategoryOptions.value[0]
  }
  onCreateCategoryChange()
}

function onCreateCategoryChange() {
  if (!createAccountTypeOptions.value.includes(createForm.accountType)) {
    createForm.accountType = createAccountTypeOptions.value[0]
  }
}

function resetCreateForm() {
  createForm.accountCode = ''
  createForm.accountName = ''
  createForm.accountGroup = 'Asset'
  createForm.accountCategory = 'CurrentAsset'
  createForm.accountType = 'Cash'
  createForm.parentAccountId = null
  createForm.isPostingAllowed = true
  createForm.currencyId = null
  createForm.effectiveDateInput = new Date()
  createForm.remark = ''
}

const updatingAccount = ref<AccountDto | null>(null)
const updateForm = reactive<UpdateAccountRequest>({
  accountName: '',
  accountCategory: 'CurrentAsset',
  accountType: 'Cash',
  isPostingAllowed: true,
  currencyId: null,
  remark: ''
})

const updateAccountCategoryOptions = computed<AccountCategory[]>(() =>
  updatingAccount.value ? ACCOUNT_CATEGORIES_BY_GROUP[updatingAccount.value.accountGroup] : []
)
const updateAccountTypeOptions = computed<AccountType[]>(() => ACCOUNT_TYPES_BY_CATEGORY[updateForm.accountCategory])

function onUpdateCategoryChange() {
  if (!updateAccountTypeOptions.value.includes(updateForm.accountType)) {
    updateForm.accountType = updateAccountTypeOptions.value[0]
  }
}

const reparentingAccount = ref<AccountDto | null>(null)
const reparentTargetId = ref<string | null>(null)

async function load() {
  loading.value = true
  try {
    const result = await accountsApi.search(1, 100, {
      accountGroup: filterGroup.value,
      status: filterStatus.value
    })
    accounts.value = result.items
  } finally {
    loading.value = false
  }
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
    await accountsApi.create({
      accountCode: createForm.accountCode,
      accountName: createForm.accountName,
      accountGroup: createForm.accountGroup,
      accountCategory: createForm.accountCategory,
      accountType: createForm.accountType,
      parentAccountId: createForm.parentAccountId || null,
      isPostingAllowed: createForm.isPostingAllowed,
      currencyId: createForm.currencyId || null,
      effectiveDate: toIsoDate(createForm.effectiveDateInput) ?? todayIso(),
      remark: createForm.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Account. The Account Code must be unique within the Company, the Account Category must be consistent with the Account Group, the Account Type must be consistent with the Account Category, and (if a Parent is set) the Parent must exist and share the same Account Group.'
  } finally {
    saving.value = false
  }
}

function openUpdateDialog(account: AccountDto) {
  updatingAccount.value = account
  updateForm.accountName = account.accountName
  updateForm.accountCategory = account.accountCategory
  updateForm.accountType = account.accountType
  updateForm.isPostingAllowed = account.isPostingAllowed
  updateForm.currencyId = account.currencyId ?? null
  updateForm.remark = account.remark ?? ''
  errorMessage.value = null
  showUpdateDialog.value = true
}

async function saveUpdate() {
  if (!updatingAccount.value) return
  saving.value = true
  errorMessage.value = null
  try {
    await accountsApi.update(updatingAccount.value.id, {
      accountName: updateForm.accountName,
      accountCategory: updateForm.accountCategory,
      accountType: updateForm.accountType,
      isPostingAllowed: updateForm.isPostingAllowed,
      currencyId: updateForm.currencyId || null,
      remark: updateForm.remark || null
    })
    showUpdateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to update Account. It may be Closed (Closed Accounts are immutable), or the Account Category/Account Type may not be consistent with its Account Group.'
  } finally {
    saving.value = false
  }
}

function openReparentDialog(account: AccountDto) {
  reparentingAccount.value = account
  reparentTargetId.value = account.parentAccountId ?? null
  errorMessage.value = null
  showReparentDialog.value = true
}

async function saveReparent() {
  if (!reparentingAccount.value) return
  saving.value = true
  errorMessage.value = null
  try {
    await accountsApi.reparent(reparentingAccount.value.id, { newParentAccountId: reparentTargetId.value || null })
    showReparentDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to reparent Account. An Account cannot be its own Parent, the new Parent must exist in the same Company, and it must share the same Account Group.'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Account may have changed since it was loaded, or it may be Closed (Closed Accounts are immutable).'
  }
}

const activate = (id: string) => withAction(() => accountsApi.activate(id))
const deactivate = (id: string) => withAction(() => accountsApi.deactivate(id))

async function close(id: string) {
  if (!confirm('Close this Account? Closing is permanent - a Closed Account can never be reactivated, updated or reparented again.')) {
    return
  }
  await withAction(() => accountsApi.close(id))
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Inactive':
      return 'warn'
    case 'Closed':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="account-list">
    <div class="account-list__header">
      <h1>Chart of Accounts</h1>
      <Button
        v-if="auth.hasPermission('Finance.Account.Create')"
        label="New Account"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="account-list__hint">
      The Chart of Accounts is the multi-level, Company-scoped structure every later Finance feature
      (Journal, Voucher, General Ledger, AR, AP) will post against or report on. This sprint is structural
      only - no posting logic exists yet.
    </p>

    <div class="account-list__filters">
      <Select v-model="filterGroup" :options="ACCOUNT_GROUPS" placeholder="All Account Groups" showClear @change="load" />
      <Select v-model="filterStatus" :options="ACCOUNT_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <p v-if="errorMessage" class="account-list__error">{{ errorMessage }}</p>

    <DataTable :value="accounts" :loading="loading" dataKey="id">
      <Column field="accountCode" header="Code" />
      <Column field="accountName" header="Name" />
      <Column field="accountGroup" header="Group" />
      <Column field="accountCategory" header="Category" />
      <Column field="accountType" header="Type" />
      <Column header="Posting Allowed">
        <template #body="{ data }">
          <Tag :value="data.isPostingAllowed ? 'Yes' : 'No'" :severity="data.isPostingAllowed ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="effectiveDate" header="Effective Date" />
      <Column header="Actions">
        <template #body="{ data }">
          <div class="account-list__actions">
            <Button
              v-if="auth.hasPermission('Finance.Account.Update') && data.status !== 'Closed'"
              label="Edit" size="small" text @click="openUpdateDialog(data)"
            />
            <Button
              v-if="auth.hasPermission('Finance.Account.Reparent') && data.status !== 'Closed'"
              label="Reparent" size="small" text @click="openReparentDialog(data)"
            />
            <Button
              v-if="auth.hasPermission('Finance.Account.Activate') && data.status === 'Inactive'"
              label="Activate" size="small" text @click="activate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Finance.Account.Deactivate') && data.status === 'Active'"
              label="Deactivate" size="small" text severity="secondary" @click="deactivate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('Finance.Account.Close') && data.status !== 'Closed'"
              label="Close" size="small" text severity="danger" @click="close(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Account" modal :style="{ width: '32rem' }">
      <div class="account-list__field">
        <label for="accountCode">Account Code</label>
        <InputText id="accountCode" v-model="createForm.accountCode" placeholder="e.g. 1000" />
      </div>
      <div class="account-list__field">
        <label for="accountName">Account Name</label>
        <InputText id="accountName" v-model="createForm.accountName" />
      </div>
      <div class="account-list__row">
        <div class="account-list__field">
          <label for="accountGroup">Account Group</label>
          <Select id="accountGroup" v-model="createForm.accountGroup" :options="ACCOUNT_GROUPS" @change="onCreateGroupChange" />
        </div>
        <div class="account-list__field">
          <label for="accountCategory">Account Category</label>
          <Select
            id="accountCategory" v-model="createForm.accountCategory" :options="createAccountCategoryOptions"
            @change="onCreateCategoryChange"
          />
        </div>
        <div class="account-list__field">
          <label for="accountType">Account Type</label>
          <Select id="accountType" v-model="createForm.accountType" :options="createAccountTypeOptions" />
        </div>
      </div>
      <div class="account-list__field">
        <label for="parentAccountId">Parent Account Id (optional)</label>
        <InputText id="parentAccountId" v-model="createForm.parentAccountId" placeholder="Leave empty for a root Account" />
      </div>
      <div class="account-list__field account-list__checkbox">
        <Checkbox v-model="createForm.isPostingAllowed" binary inputId="isPostingAllowed" />
        <label for="isPostingAllowed">Posting Allowed</label>
      </div>
      <div class="account-list__row">
        <div class="account-list__field">
          <label for="currencyId">Currency Id (optional)</label>
          <InputText id="currencyId" v-model="createForm.currencyId" placeholder="Leave empty for functional currency" />
        </div>
        <div class="account-list__field">
          <label for="effectiveDate">Effective Date</label>
          <DatePicker id="effectiveDate" v-model="createForm.effectiveDateInput" showIcon />
        </div>
      </div>
      <div class="account-list__field">
        <label for="remark">Remark</label>
        <InputText id="remark" v-model="createForm.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showUpdateDialog" header="Edit Account" modal :style="{ width: '32rem' }">
      <div class="account-list__field">
        <label for="updateAccountName">Account Name</label>
        <InputText id="updateAccountName" v-model="updateForm.accountName" />
      </div>
      <div class="account-list__row">
        <div class="account-list__field">
          <label for="updateAccountCategory">Account Category</label>
          <Select
            id="updateAccountCategory" v-model="updateForm.accountCategory" :options="updateAccountCategoryOptions"
            @change="onUpdateCategoryChange"
          />
        </div>
        <div class="account-list__field">
          <label for="updateAccountType">Account Type</label>
          <Select id="updateAccountType" v-model="updateForm.accountType" :options="updateAccountTypeOptions" />
        </div>
      </div>
      <div class="account-list__field account-list__checkbox">
        <Checkbox v-model="updateForm.isPostingAllowed" binary inputId="updateIsPostingAllowed" />
        <label for="updateIsPostingAllowed">Posting Allowed</label>
      </div>
      <div class="account-list__field">
        <label for="updateCurrencyId">Currency Id (optional)</label>
        <InputText id="updateCurrencyId" v-model="updateForm.currencyId" placeholder="Leave empty for functional currency" />
      </div>
      <div class="account-list__field">
        <label for="updateRemark">Remark</label>
        <InputText id="updateRemark" v-model="updateForm.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showUpdateDialog = false" />
        <Button label="Save" :loading="saving" @click="saveUpdate" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReparentDialog" header="Reparent Account" modal :style="{ width: '28rem' }">
      <p class="account-list__hint">
        Choose a new Parent Account Id, or leave empty to detach this Account to the root of the tree. The
        new Parent must belong to the same Company and share this Account's own Account Group.
      </p>
      <div class="account-list__field">
        <label for="reparentTargetId">New Parent Account Id (optional)</label>
        <InputText id="reparentTargetId" v-model="reparentTargetId" placeholder="Leave empty to detach to root" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showReparentDialog = false" />
        <Button label="Save" :loading="saving" @click="saveReparent" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.account-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.account-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 44rem;
  margin-bottom: 1rem;
}
.account-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.account-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.account-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.account-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.account-list__checkbox {
  flex-direction: row;
  align-items: center;
  gap: 0.5rem;
}
.account-list__row {
  display: flex;
  gap: 0.75rem;
}
.account-list__row .account-list__field {
  flex: 1;
}
</style>
