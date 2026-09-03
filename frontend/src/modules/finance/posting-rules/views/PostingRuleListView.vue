<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { postingRulesApi } from '../api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import { KNOWN_EVENT_TYPES, type CreatePostingRuleRequest, type PostingRuleDto, type UpdatePostingRuleRequest } from '../types'
import type { AccountDto } from '../../accounts/types'

const auth = useAuthStore()
const postingRules = ref<PostingRuleDto[]>([])
const accounts = ref<AccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)
const busy = ref(false)

const filterActive = ref<boolean | null>(null)

const showCreateDialog = ref(false)
const showUpdateDialog = ref(false)
const saving = ref(false)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function accountLabel(id: string): string {
  const account = accounts.value.find((a) => a.id === id)
  return account ? `${account.accountCode} - ${account.accountName}` : id
}

const createForm = reactive<CreatePostingRuleRequest>({
  eventType: KNOWN_EVENT_TYPES[0],
  direction: null,
  debitAccountId: '',
  creditAccountId: ''
})

function resetCreateForm() {
  createForm.eventType = KNOWN_EVENT_TYPES[0]
  createForm.direction = null
  createForm.debitAccountId = ''
  createForm.creditAccountId = ''
}

const updatingRule = ref<PostingRuleDto | null>(null)
const updateForm = reactive<UpdatePostingRuleRequest>({
  debitAccountId: '',
  creditAccountId: ''
})

async function load() {
  loading.value = true
  try {
    const result = await postingRulesApi.search(1, 100, filterActive.value)
    postingRules.value = result.items
  } finally {
    loading.value = false
  }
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
    await postingRulesApi.create({
      eventType: createForm.eventType,
      direction: createForm.direction || null,
      debitAccountId: createForm.debitAccountId,
      creditAccountId: createForm.creditAccountId
    })
    showCreateDialog.value = false
    await load()
  } catch {
    errorMessage.value =
      'Failed to create Posting Rule. Both Accounts must exist, belong to this Company, have Posting Allowed and be Active, and this Company may have at most one Active rule per (EventType, Direction) pair.'
  } finally {
    saving.value = false
  }
}

function openUpdateDialog(rule: PostingRuleDto) {
  updatingRule.value = rule
  updateForm.debitAccountId = rule.debitAccountId
  updateForm.creditAccountId = rule.creditAccountId
  errorMessage.value = null
  showUpdateDialog.value = true
}

async function saveUpdate() {
  if (!updatingRule.value) return
  saving.value = true
  errorMessage.value = null
  try {
    await postingRulesApi.update(updatingRule.value.id, {
      debitAccountId: updateForm.debitAccountId,
      creditAccountId: updateForm.creditAccountId
    })
    showUpdateDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to update Posting Rule. Both Accounts must exist, belong to this Company, have Posting Allowed and be Active.'
  } finally {
    saving.value = false
  }
}

async function deactivate(rule: PostingRuleDto) {
  if (!confirm(`Deactivate the Posting Rule for ${rule.eventType}${rule.direction ? ` / ${rule.direction}` : ''}?`)) {
    return
  }
  busy.value = true
  errorMessage.value = null
  try {
    await postingRulesApi.deactivate(rule.id)
    await load()
  } catch {
    errorMessage.value = 'Failed to deactivate Posting Rule.'
  } finally {
    busy.value = false
  }
}

onMounted(() => {
  load()
  loadAccounts()
})
</script>

<template>
  <div class="posting-rule-list">
    <div class="posting-rule-list__header">
      <h1>Posting Rules</h1>
      <Button
        v-if="auth.hasPermission('Finance.PostingRule.Create')"
        label="New Posting Rule"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="posting-rule-list__hint">
      Posting Rules are the configurable mapping deciding which two Accounts a business event debits/credits
      - no automatic posting ever hardcodes an Account. Valid <code>EventType</code> values today are
      <code>InventoryTransactionPosted</code>, <code>InventoryValuePosted</code> and
      <code>InventoryCostAdjusted</code>. One Company may have at most one Active rule per
      (EventType, Direction) pair.
    </p>

    <div class="posting-rule-list__filters">
      <Select
        v-model="filterActive"
        :options="[{ label: 'Active', value: true }, { label: 'Inactive', value: false }]"
        optionLabel="label"
        optionValue="value"
        placeholder="All Statuses"
        showClear
        @change="load"
      />
    </div>

    <p v-if="errorMessage" class="posting-rule-list__error">{{ errorMessage }}</p>

    <DataTable :value="postingRules" :loading="loading" dataKey="id">
      <Column field="eventType" header="Event Type" />
      <Column header="Direction">
        <template #body="{ data }">{{ data.direction ?? '-' }}</template>
      </Column>
      <Column header="Debit Account">
        <template #body="{ data }">{{ accountLabel(data.debitAccountId) }}</template>
      </Column>
      <Column header="Credit Account">
        <template #body="{ data }">{{ accountLabel(data.creditAccountId) }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.isActive ? 'Active' : 'Inactive'" :severity="data.isActive ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="posting-rule-list__actions">
            <Button
              v-if="auth.hasPermission('Finance.PostingRule.Update') && data.isActive"
              label="Edit" size="small" text @click="openUpdateDialog(data)"
            />
            <Button
              v-if="auth.hasPermission('Finance.PostingRule.Deactivate') && data.isActive"
              label="Deactivate" size="small" text severity="danger" :loading="busy" @click="deactivate(data)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Posting Rule" modal :style="{ width: '32rem' }">
      <div class="posting-rule-list__field">
        <label for="eventType">Event Type</label>
        <InputText id="eventType" v-model="createForm.eventType" list="event-type-options" />
        <datalist id="event-type-options">
          <option v-for="eventType in KNOWN_EVENT_TYPES" :key="eventType" :value="eventType" />
        </datalist>
        <small>Known values: {{ KNOWN_EVENT_TYPES.join(', ') }}</small>
      </div>
      <div class="posting-rule-list__field">
        <label for="direction">Direction (optional)</label>
        <InputText id="direction" v-model="createForm.direction" placeholder="e.g. In / Out - leave empty if not applicable" />
      </div>
      <div class="posting-rule-list__field">
        <label for="debitAccountId">Debit Account</label>
        <Select
          id="debitAccountId" v-model="createForm.debitAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select a Debit Account"
        />
      </div>
      <div class="posting-rule-list__field">
        <label for="creditAccountId">Credit Account</label>
        <Select
          id="creditAccountId" v-model="createForm.creditAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select a Credit Account"
        />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showUpdateDialog" header="Edit Posting Rule" modal :style="{ width: '32rem' }">
      <div class="posting-rule-list__field">
        <label for="updateDebitAccountId">Debit Account</label>
        <Select
          id="updateDebitAccountId" v-model="updateForm.debitAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select a Debit Account"
        />
      </div>
      <div class="posting-rule-list__field">
        <label for="updateCreditAccountId">Credit Account</label>
        <Select
          id="updateCreditAccountId" v-model="updateForm.creditAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select a Credit Account"
        />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showUpdateDialog = false" />
        <Button label="Save" :loading="saving" @click="saveUpdate" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.posting-rule-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.posting-rule-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.posting-rule-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.posting-rule-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.posting-rule-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.posting-rule-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.posting-rule-list__field small {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
