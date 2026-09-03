<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import FileUpload from 'primevue/fileupload'
import { bankStatementsApi } from '../api'
import { bankAccountsApi } from '../../bank-accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import type { BankStatementDto } from '../types'
import type { BankAccountDto } from '../../bank-accounts/types'

const auth = useAuthStore()
const router = useRouter()

const statements = ref<BankStatementDto[]>([])
const bankAccounts = ref<BankAccountDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)
const importResultMessage = ref<string | null>(null)

const filterBankAccountId = ref<string | null>(null)

const showImportDialog = ref(false)
const importing = ref(false)

const importForm = reactive({
  bankAccountId: '',
  statementDateInput: new Date(),
  periodStartDateInput: new Date(),
  periodEndDateInput: new Date(),
  openingBalance: 0,
  closingBalance: 0
})

const bankAccountOptions = computed(() => bankAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function bankAccountLabel(id: string): string {
  const option = bankAccountOptions.value.find((o) => o.value === id)
  return option ? option.label : id
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

function resetImportForm() {
  importForm.bankAccountId = ''
  importForm.statementDateInput = new Date()
  importForm.periodStartDateInput = new Date()
  importForm.periodEndDateInput = new Date()
  importForm.openingBalance = 0
  importForm.closingBalance = 0
}

async function load() {
  loading.value = true
  try {
    const result = await bankStatementsApi.search(1, 100, { bankAccountId: filterBankAccountId.value })
    statements.value = result.items
  } finally {
    loading.value = false
  }
}

async function loadBankAccounts() {
  const result = await bankAccountsApi.search(1, 500, { status: 'Active' })
  bankAccounts.value = result.items
}

function openImportDialog() {
  resetImportForm()
  errorMessage.value = null
  importResultMessage.value = null
  showImportDialog.value = true
}

async function onUpload(event: { files: File | File[] }) {
  const file = Array.isArray(event.files) ? event.files[0] : event.files
  if (!file) {
    return
  }

  importing.value = true
  errorMessage.value = null
  importResultMessage.value = null
  try {
    const result = await bankStatementsApi.import(
      {
        bankAccountId: importForm.bankAccountId,
        statementDate: toIsoDate(importForm.statementDateInput),
        periodStartDate: toIsoDate(importForm.periodStartDateInput),
        periodEndDate: toIsoDate(importForm.periodEndDateInput),
        openingBalance: importForm.openingBalance,
        closingBalance: importForm.closingBalance
      },
      file
    )
    importResultMessage.value = result.wasAlreadyImported
      ? 'This exact file was already imported - returning the existing Bank Statement (no duplicate created).'
      : `Imported ${result.linesImported} line(s), skipped ${result.linesSkippedAsDuplicate} duplicate line(s).`
    await load()
  } catch {
    errorMessage.value =
      'Failed to import Bank Statement. A Bank Account is required and the file must be a CSV with Date, Description, Amount, Reference columns.'
  } finally {
    importing.value = false
  }
}

function openDetail(statement: BankStatementDto) {
  router.push({ name: 'finance-bank-statement-detail', params: { id: statement.id } })
}

onMounted(() => {
  load()
  loadBankAccounts()
})
</script>

<template>
  <div class="bank-statement-list">
    <div class="bank-statement-list__header">
      <h1>Bank Statements</h1>
      <Button v-if="auth.hasPermission('Finance.BankStatement.Import')" label="Import Statement" icon="pi pi-upload" @click="openImportDialog" />
    </div>

    <p class="bank-statement-list__hint">
      A Bank Statement is an external, immutable document - imported, never authored or edited. Its Lines are
      matched against Bank Transactions during Reconciliation. Re-importing an identical file is a no-op that
      returns the existing Statement.
    </p>

    <div class="bank-statement-list__filters">
      <Select
        v-model="filterBankAccountId" :options="bankAccountOptions" optionLabel="label" optionValue="value"
        placeholder="All Bank Accounts" showClear @change="load"
      />
    </div>

    <p v-if="errorMessage" class="bank-statement-list__error">{{ errorMessage }}</p>

    <DataTable :value="statements" :loading="loading" dataKey="id">
      <Column header="Bank Account">
        <template #body="{ data }">{{ bankAccountLabel(data.bankAccountId) }}</template>
      </Column>
      <Column field="statementDate" header="Statement Date" />
      <Column field="periodStartDate" header="Period Start" />
      <Column field="periodEndDate" header="Period End" />
      <Column field="openingBalance" header="Opening Balance" />
      <Column field="closingBalance" header="Closing Balance" />
      <Column field="importedFileName" header="File" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" severity="info" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showImportDialog" header="Import Bank Statement" modal :style="{ width: '32rem' }">
      <p v-if="importResultMessage" class="bank-statement-list__result">{{ importResultMessage }}</p>
      <p v-if="errorMessage" class="bank-statement-list__error">{{ errorMessage }}</p>

      <div class="bank-statement-list__field">
        <label for="importBankAccountId">Bank Account</label>
        <Select
          id="importBankAccountId" v-model="importForm.bankAccountId" :options="bankAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div class="bank-statement-list__field">
        <label for="statementDate">Statement Date</label>
        <DatePicker id="statementDate" v-model="importForm.statementDateInput" showIcon />
      </div>
      <div class="bank-statement-list__field">
        <label for="periodStartDate">Period Start Date</label>
        <DatePicker id="periodStartDate" v-model="importForm.periodStartDateInput" showIcon />
      </div>
      <div class="bank-statement-list__field">
        <label for="periodEndDate">Period End Date</label>
        <DatePicker id="periodEndDate" v-model="importForm.periodEndDateInput" showIcon />
      </div>
      <div class="bank-statement-list__field">
        <label for="openingBalance">Opening Balance</label>
        <InputNumber id="openingBalance" v-model="importForm.openingBalance" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="bank-statement-list__field">
        <label for="closingBalance">Closing Balance</label>
        <InputNumber id="closingBalance" v-model="importForm.closingBalance" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="bank-statement-list__field">
        <label>CSV File (Date, Description, Amount, Reference)</label>
        <FileUpload
          mode="basic" :auto="true" :multiple="false" accept=".csv,text/csv" :customUpload="true" chooseLabel="Choose CSV File"
          :disabled="importing || !importForm.bankAccountId" @uploader="onUpload"
        />
      </div>

      <template #footer>
        <Button label="Close" text @click="showImportDialog = false" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.bank-statement-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.bank-statement-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.bank-statement-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.bank-statement-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.bank-statement-list__result {
  color: var(--p-green-600, #16a34a);
  margin-bottom: 0.75rem;
}
.bank-statement-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
