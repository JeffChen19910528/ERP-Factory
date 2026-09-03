<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import Checkbox from 'primevue/checkbox'
import { cashReconciliationApi } from '../api'
import { cashAccountsApi } from '../../cash-accounts/api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import type { CashReconciliationDto } from '../types'
import type { CashAccountDto } from '../../cash-accounts/types'
import type { FiscalYearDto } from '../../fiscal-years/types'

const route = useRoute()
const router = useRouter()

const reconciliation = ref<CashReconciliationDto | null>(null)
const cashAccounts = ref<CashAccountDto[]>([])
const fiscalYears = ref<FiscalYearDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const createForm = reactive({
  cashAccountId: '',
  statementDateInput: new Date(),
  statementBalance: 0
})

const closingForm = reactive({ fiscalPeriodId: '' })

const cashAccountOptions = computed(() => cashAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))
const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) => year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber}`, value: p.id })))
)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

async function loadCashAccounts() {
  const result = await cashAccountsApi.search(1, 500, { status: 'Active' })
  cashAccounts.value = result.items
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function load() {
  const id = route.params.id as string | undefined
  if (id) {
    reconciliation.value = await cashReconciliationApi.getById(id)
  }
}

async function startReconciliation() {
  busy.value = true
  errorMessage.value = null
  try {
    const id = await cashReconciliationApi.create({
      cashAccountId: createForm.cashAccountId,
      statementDate: toIsoDate(createForm.statementDateInput),
      statementBalance: createForm.statementBalance
    })
    router.push({ name: 'finance-cash-reconciliation-detail', params: { id } })
  } catch {
    errorMessage.value = 'Failed to create Cash Reconciliation. A Cash Account is required.'
  } finally {
    busy.value = false
  }
}

async function toggleLine(cashTransactionId: string) {
  if (!reconciliation.value) return
  busy.value = true
  try {
    await cashReconciliationApi.toggleLine(reconciliation.value.id, cashTransactionId)
    await load()
  } finally {
    busy.value = false
  }
}

async function complete() {
  if (!reconciliation.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await cashReconciliationApi.complete(reconciliation.value.id)
    await load()
  } catch {
    errorMessage.value = 'Failed to Complete this Cash Reconciliation. The cleared Balance must match the Statement Balance.'
  } finally {
    busy.value = false
  }
}

async function closePeriod() {
  if (!reconciliation.value) return
  busy.value = true
  errorMessage.value = null
  try {
    await cashReconciliationApi.closeCashPeriod({
      cashAccountId: reconciliation.value.cashAccountId,
      fiscalPeriodId: closingForm.fiscalPeriodId
    })
    errorMessage.value = null
  } catch {
    errorMessage.value =
      'Failed to Close this Cash Period. A Completed Reconciliation covering the Period End Date is required, with no remaining Draft or PendingApproval Cash Transactions.'
  } finally {
    busy.value = false
  }
}

onMounted(() => {
  loadCashAccounts()
  loadFiscalYears()
  load()
})
</script>

<template>
  <div class="cash-reconciliation">
    <h1>Cash Reconciliation</h1>

    <p v-if="errorMessage" class="cash-reconciliation__error">{{ errorMessage }}</p>

    <template v-if="!reconciliation">
      <p class="cash-reconciliation__hint">
        Reconciles one Cash Account's own Posted, not-yet-reconciled Cash Transactions against an externally
        supplied Statement Balance as of one Statement Date.
      </p>
      <div class="cash-reconciliation__field">
        <label for="cashAccountId">Cash Account</label>
        <Select
          id="cashAccountId" v-model="createForm.cashAccountId" :options="cashAccountOptions" optionLabel="label"
          optionValue="value" filter
        />
      </div>
      <div class="cash-reconciliation__field">
        <label for="statementDate">Statement Date</label>
        <DatePicker id="statementDate" v-model="createForm.statementDateInput" showIcon />
      </div>
      <div class="cash-reconciliation__field">
        <label for="statementBalance">Statement Balance</label>
        <InputNumber id="statementBalance" v-model="createForm.statementBalance" mode="decimal" :minFractionDigits="2" />
      </div>
      <Button label="Start Reconciliation" :loading="busy" @click="startReconciliation" />
    </template>

    <template v-else>
      <div class="cash-reconciliation__header">
        <Tag :value="reconciliation.status" :severity="reconciliation.status === 'Completed' ? 'success' : 'info'" />
      </div>
      <dl class="cash-reconciliation__meta">
        <dt>Statement Date</dt>
        <dd>{{ reconciliation.statementDate }}</dd>
        <dt>Opening Balance</dt>
        <dd>{{ reconciliation.openingBalance }}</dd>
        <dt>Statement Balance</dt>
        <dd>{{ reconciliation.statementBalance }}</dd>
        <dt>Cleared Balance</dt>
        <dd>{{ reconciliation.clearedBalance.toFixed(2) }}</dd>
      </dl>

      <DataTable :value="reconciliation.lines" dataKey="id">
        <Column header="Cleared">
          <template #body="{ data }">
            <Checkbox
              :modelValue="data.cleared" binary :disabled="reconciliation.status === 'Completed'"
              @update:modelValue="toggleLine(data.cashTransactionId)"
            />
          </template>
        </Column>
        <Column field="cashTransactionId" header="Cash Transaction" />
        <Column field="signedAmount" header="Signed Amount" />
      </DataTable>

      <Button
        v-if="reconciliation.status === 'Draft'" label="Complete" class="cash-reconciliation__complete"
        :loading="busy" @click="complete"
      />

      <template v-if="reconciliation.status === 'Completed'">
        <h2>Close Cash Period</h2>
        <p class="cash-reconciliation__hint">
          Locks this Cash Account against new postings for the chosen Fiscal Period, once this Reconciliation
          already covers the Period's own End Date.
        </p>
        <div class="cash-reconciliation__field">
          <label for="fiscalPeriodId">Fiscal Period</label>
          <Select
            id="fiscalPeriodId" v-model="closingForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
            optionValue="value" filter
          />
        </div>
        <Button label="Close Period" severity="danger" :loading="busy" @click="closePeriod" />
      </template>
    </template>
  </div>
</template>

<style scoped>
.cash-reconciliation__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.cash-reconciliation__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.cash-reconciliation__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.cash-reconciliation__header {
  margin-bottom: 0.5rem;
}
.cash-reconciliation__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.cash-reconciliation__complete {
  margin-top: 1rem;
}
</style>
