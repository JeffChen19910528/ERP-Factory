<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { bankReconciliationApi } from '../api'
import { bankAccountsApi } from '../../bank-accounts/api'
import { bankStatementsApi } from '../../bank-statements/api'
import { bankTransactionsApi } from '../../bank-transactions/api'
import { accountsApi } from '../../accounts/api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import type { BankReconciliationDto, BankReconciliationLineDto } from '../types'
import type { BankAccountDto } from '../../bank-accounts/types'
import type { BankStatementDto } from '../../bank-statements/types'
import type { BankTransactionDto } from '../../bank-transactions/types'
import type { AccountDto } from '../../accounts/types'
import type { FiscalYearDto } from '../../fiscal-years/types'

const route = useRoute()
const router = useRouter()

const reconciliation = ref<BankReconciliationDto | null>(null)
const statement = ref<BankStatementDto | null>(null)
const bankAccounts = ref<BankAccountDto[]>([])
const bankStatements = ref<BankStatementDto[]>([])
const postedTransactions = ref<BankTransactionDto[]>([])
const glAccounts = ref<AccountDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const createForm = reactive({
  bankAccountId: '',
  statementId: ''
})

const closingForm = reactive({ fiscalPeriodId: '' })

const showMatchDialog = ref(false)
const matchLine = ref<BankReconciliationLineDto | null>(null)
const matchForm = reactive({ bankTransactionId: '' })

const showAdjustDialog = ref(false)
const adjustLine = ref<BankReconciliationLineDto | null>(null)
const adjustForm = reactive({
  transactionNumber: '',
  counterpartAccountId: '',
  fiscalPeriodId: ''
})

const bankAccountOptions = computed(() => bankAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const statementOptions = computed(() =>
  bankStatements.value
    .filter((s) => s.bankAccountId === createForm.bankAccountId)
    .map((s) => ({ label: `${s.statementDate} - ${s.importedFileName}`, value: s.id }))
)
const postedTransactionOptions = computed(() =>
  postedTransactions.value.map((t) => ({ label: `${t.transactionNumber} (${t.transactionType}, ${t.signedAmount})`, value: t.id }))
)
const glAccountOptions = computed(() => glAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.filter((p) => p.status === 'Open').map((p) => ({ label: `${year.code} - P${p.periodNumber}`, value: p.id }))
  )
)

const clearedBalance = computed(() => {
  if (!reconciliation.value) return 0
  return reconciliation.value.lines
    .filter((line) => line.cleared)
    .reduce((sum, line) => {
      const transaction = postedTransactions.value.find((t) => t.id === line.bankTransactionId)
      return sum + (transaction ? transaction.signedAmount : 0)
    }, reconciliation.value.openingBalance)
})

function statementLineFor(line: BankReconciliationLineDto) {
  return statement.value?.lines.find((l) => l.id === line.bankStatementLineId) ?? null
}

async function loadBankAccounts() {
  const result = await bankAccountsApi.search(1, 500, { status: 'Active' })
  bankAccounts.value = result.items
}

async function loadBankStatements() {
  const result = await bankStatementsApi.search(1, 200)
  bankStatements.value = result.items
}

async function loadGlAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  glAccounts.value = result.items.filter((a) => a.isPostingAllowed)
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadPostedTransactions(bankAccountId: string) {
  const result = await bankTransactionsApi.search(1, 500, { bankAccountId, status: 'Posted' })
  postedTransactions.value = result.items
}

async function load() {
  const id = route.params.id as string | undefined
  if (id) {
    reconciliation.value = await bankReconciliationApi.getById(id)
    statement.value = await bankStatementsApi.getById(reconciliation.value.statementId)
    await loadPostedTransactions(reconciliation.value.bankAccountId)
  }
}

async function startReconciliation() {
  busy.value = true
  errorMessage.value = null
  try {
    const id = await bankReconciliationApi.create({
      bankAccountId: createForm.bankAccountId,
      statementId: createForm.statementId
    })
    router.push({ name: 'finance-bank-reconciliation-detail', params: { id } })
  } catch {
    errorMessage.value = 'Failed to create Bank Reconciliation. A Bank Account and an imported Statement for it are required.'
  } finally {
    busy.value = false
  }
}

function openMatchDialog(line: BankReconciliationLineDto) {
  matchLine.value = line
  matchForm.bankTransactionId = ''
  errorMessage.value = null
  showMatchDialog.value = true
}

async function confirmMatch() {
  if (!reconciliation.value || !matchLine.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await bankReconciliationApi.matchLine(reconciliation.value.id, matchLine.value.bankStatementLineId, {
      bankTransactionId: matchForm.bankTransactionId
    })
    showMatchDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to match this Statement Line. This Reconciliation must still be Draft.'
  } finally {
    busy.value = false
  }
}

function openAdjustDialog(line: BankReconciliationLineDto) {
  adjustLine.value = line
  adjustForm.transactionNumber = ''
  adjustForm.counterpartAccountId = ''
  adjustForm.fiscalPeriodId = ''
  errorMessage.value = null
  showAdjustDialog.value = true
}

async function confirmAdjust() {
  if (!reconciliation.value || !adjustLine.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await bankReconciliationApi.adjustLine(reconciliation.value.id, adjustLine.value.bankStatementLineId, {
      transactionNumber: adjustForm.transactionNumber,
      counterpartAccountId: adjustForm.counterpartAccountId,
      fiscalPeriodId: adjustForm.fiscalPeriodId
    })
    showAdjustDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to create Reconciliation Adjustment. This Reconciliation must still be Draft.'
  } finally {
    busy.value = false
  }
}

async function complete() {
  if (!reconciliation.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await bankReconciliationApi.complete(reconciliation.value.id)
    await load()
  } catch {
    errorMessage.value = 'Failed to Complete this Bank Reconciliation. The cleared Balance must match the Statement Balance.'
  } finally {
    busy.value = false
  }
}

async function closePeriod() {
  if (!reconciliation.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await bankReconciliationApi.closeBankPeriod({
      bankAccountId: reconciliation.value.bankAccountId,
      fiscalPeriodId: closingForm.fiscalPeriodId
    })
    errorMessage.value = null
  } catch {
    errorMessage.value =
      'Failed to Close this Bank Period. A Completed Reconciliation covering the Period End Date is required, with no remaining Draft or PendingApproval Bank Transactions.'
  } finally {
    busy.value = false
  }
}

function matchStatusLabel(line: BankReconciliationLineDto): string {
  if (line.matchType) return line.matchType
  return 'Unmatched'
}

function matchStatusSeverity(line: BankReconciliationLineDto): 'success' | 'info' | 'warn' | 'secondary' {
  if (line.matchType === 'Adjustment') return 'info'
  if (line.matchType) return 'success'
  return 'warn'
}

onMounted(() => {
  loadBankAccounts()
  loadBankStatements()
  loadGlAccounts()
  loadFiscalYears()
  load()
})
</script>

<template>
  <div class="bank-reconciliation">
    <h1>Bank Reconciliation</h1>

    <p v-if="errorMessage" class="bank-reconciliation__error">{{ errorMessage }}</p>

    <template v-if="!reconciliation">
      <p class="bank-reconciliation__hint">
        Reconciles one Bank Account's own imported Statement against its Posted, not-yet-reconciled Bank
        Transactions. Creating a Reconciliation auto-matches Statement Lines by amount/date/reference; the
        rest are left Unmatched for Manual Match or Adjustment.
      </p>
      <div class="bank-reconciliation__field">
        <label for="bankAccountId">Bank Account</label>
        <Select
          id="bankAccountId" v-model="createForm.bankAccountId" :options="bankAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div class="bank-reconciliation__field">
        <label for="statementId">Bank Statement</label>
        <Select
          id="statementId" v-model="createForm.statementId" :options="statementOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select an imported Statement for this Bank Account"
        />
      </div>
      <Button label="Start Reconciliation" :loading="busy" @click="startReconciliation" />
    </template>

    <template v-else>
      <div class="bank-reconciliation__header">
        <Tag :value="reconciliation.status" :severity="reconciliation.status === 'Completed' ? 'success' : 'info'" />
      </div>
      <dl class="bank-reconciliation__meta">
        <dt>Bank Account</dt>
        <dd>{{ reconciliation.bankAccountId }}</dd>
        <dt>Statement</dt>
        <dd>{{ reconciliation.statementId }}</dd>
        <dt>Opening Balance</dt>
        <dd>{{ reconciliation.openingBalance }}</dd>
        <dt>Statement Balance</dt>
        <dd>{{ reconciliation.statementBalance }}</dd>
        <dt>Cleared Balance</dt>
        <dd>{{ clearedBalance.toFixed(2) }}</dd>
      </dl>

      <h2>Statement Lines</h2>
      <DataTable :value="reconciliation.lines" dataKey="id">
        <Column header="Line Date">
          <template #body="{ data }">{{ statementLineFor(data)?.lineDate ?? '-' }}</template>
        </Column>
        <Column header="Description">
          <template #body="{ data }">{{ statementLineFor(data)?.description ?? '-' }}</template>
        </Column>
        <Column header="Amount">
          <template #body="{ data }">{{ statementLineFor(data)?.amount ?? '-' }}</template>
        </Column>
        <Column header="Match">
          <template #body="{ data }">
            <Tag :value="matchStatusLabel(data)" :severity="matchStatusSeverity(data)" />
          </template>
        </Column>
        <Column field="bankTransactionId" header="Matched Bank Transaction">
          <template #body="{ data }">{{ data.bankTransactionId ?? '-' }}</template>
        </Column>
        <Column header="Cleared">
          <template #body="{ data }">{{ data.cleared ? 'Yes' : 'No' }}</template>
        </Column>
        <Column v-if="reconciliation.status === 'Draft'" header="Actions">
          <template #body="{ data }">
            <template v-if="!data.matchType">
              <Button label="Manual Match" size="small" text @click="openMatchDialog(data)" />
              <Button label="Create Adjustment" size="small" text severity="warn" @click="openAdjustDialog(data)" />
            </template>
          </template>
        </Column>
      </DataTable>

      <Button
        v-if="reconciliation.status === 'Draft'" label="Complete" class="bank-reconciliation__complete"
        :loading="busy" @click="complete"
      />

      <template v-if="reconciliation.status === 'Completed'">
        <h2>Close Bank Period</h2>
        <p class="bank-reconciliation__hint">
          Locks this Bank Account against new postings for the chosen Fiscal Period, once this Reconciliation
          already covers the Period's own End Date.
        </p>
        <div class="bank-reconciliation__field">
          <label for="fiscalPeriodId">Fiscal Period</label>
          <Select
            id="fiscalPeriodId" v-model="closingForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
            optionValue="value" filter
          />
        </div>
        <Button label="Close Period" severity="danger" :loading="busy" @click="closePeriod" />
      </template>
    </template>

    <Dialog v-model:visible="showMatchDialog" header="Manual Match" modal :style="{ width: '28rem' }">
      <p class="bank-reconciliation__hint">
        Pair this Statement Line by hand with a specific Posted, unreconciled Bank Transaction.
      </p>
      <div class="bank-reconciliation__field">
        <label for="matchBankTransactionId">Bank Transaction</label>
        <Select
          id="matchBankTransactionId" v-model="matchForm.bankTransactionId" :options="postedTransactionOptions"
          optionLabel="label" optionValue="value" filter
        />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showMatchDialog = false" />
        <Button label="Match" :loading="busy" @click="confirmMatch" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showAdjustDialog" header="Create Reconciliation Adjustment" modal :style="{ width: '28rem' }">
      <p class="bank-reconciliation__hint">
        Creates a new Posted Bank Transaction (Fee or Interest, inferred from the Line's own sign) for a
        Statement Line with no plausible matching Bank Transaction - a bank-initiated Fee/Interest never
        separately recorded, or a bank error.
      </p>
      <div class="bank-reconciliation__field">
        <label for="adjustTransactionNumber">Transaction Number</label>
        <InputText id="adjustTransactionNumber" v-model="adjustForm.transactionNumber" />
      </div>
      <div class="bank-reconciliation__field">
        <label for="adjustCounterpartAccountId">Counterpart GL Account</label>
        <Select
          id="adjustCounterpartAccountId" v-model="adjustForm.counterpartAccountId" :options="glAccountOptions"
          optionLabel="label" optionValue="value" filter
        />
      </div>
      <div class="bank-reconciliation__field">
        <label for="adjustFiscalPeriodId">Fiscal Period</label>
        <Select
          id="adjustFiscalPeriodId" v-model="adjustForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select an Open Fiscal Period"
        />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showAdjustDialog = false" />
        <Button label="Create Adjustment" severity="warn" :loading="busy" @click="confirmAdjust" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.bank-reconciliation__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.bank-reconciliation__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.bank-reconciliation__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.bank-reconciliation__header {
  margin-bottom: 0.5rem;
}
.bank-reconciliation__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.bank-reconciliation__complete {
  margin-top: 1rem;
}
</style>
