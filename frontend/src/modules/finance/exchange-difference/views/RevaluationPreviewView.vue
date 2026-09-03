<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import MultiSelect from 'primevue/multiselect'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { revaluationRunsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { useAuthStore } from '../../../../stores/auth'
import {
  EXCHANGE_DIFFERENCE_TYPES,
  REVALUATION_SCOPE_TYPES,
  SETTLEMENT_SOURCE_TYPES,
  type ExchangeDifferenceType,
  type RevaluationPreviewDto,
  type RevaluationScopeType,
  type RevaluationSettlementItemRequest,
  type SettlementSourceType
} from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

/**
 * Revaluation Preview - scope selection, a live preview table (every candidate line, Eligible and Skipped
 * alike, with its own reason), and "Create Draft" (docs/specifications/usecases/finance/
 * ExchangeDifferenceManagement.md, Lifecycle #1/#2). Preview persists nothing; Create Draft re-runs the
 * identical computation server-side immediately before persisting.
 */

const router = useRouter()
const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const foreignCurrencyAccounts = ref<AccountDto[]>([])
const allAccounts = ref<AccountDto[]>([])

const preview = ref<RevaluationPreviewDto | null>(null)
const previewing = ref(false)
const creating = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

const form = reactive({
  differenceType: 'Unrealized' as ExchangeDifferenceType,
  fiscalPeriodId: '',
  revaluationDateInput: new Date(),
  scopeType: 'AllForeignCurrencyAccounts' as RevaluationScopeType,
  scopeCurrencyId: '',
  scopeAccountIds: [] as string[],
  settlements: [] as RevaluationSettlementItemRequest[],
  exchangeGainAccountId: '',
  exchangeLossAccountId: ''
})

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods
      .filter((p) => p.status === 'Open')
      .map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const currencyOptions = computed(() => {
  const seen = new Set<string>()
  return foreignCurrencyAccounts.value
    .filter((a) => a.currencyId && !seen.has(a.currencyId) && seen.add(a.currencyId))
    .map((a) => ({ label: a.currencyId as string, value: a.currencyId as string }))
})

const foreignCurrencyAccountOptions = computed(() =>
  foreignCurrencyAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id }))
)

const accountOptions = computed(() => allAccounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const [fcResult, allResult] = await Promise.all([
    accountsApi.search(1, 500, { status: 'Active' }),
    accountsApi.search(1, 500, { status: 'Active' })
  ])
  foreignCurrencyAccounts.value = fcResult.items.filter((a) => Boolean(a.currencyId))
  allAccounts.value = allResult.items
}

function addSettlement() {
  form.settlements.push({ settlementSourceType: 'CashTransaction', settlementReferenceId: '', bookingRateDate: todayIso() })
}

function removeSettlement(index: number) {
  form.settlements.splice(index, 1)
}

function buildRequest() {
  return {
    differenceType: form.differenceType,
    fiscalPeriodId: form.fiscalPeriodId,
    revaluationDate: toIsoDate(form.revaluationDateInput),
    scopeType: form.scopeType,
    scopeCurrencyId: form.scopeType === 'Currency' ? form.scopeCurrencyId || null : null,
    scopeAccountIds: form.scopeType === 'ExplicitAccounts' ? form.scopeAccountIds : null,
    settlements: form.scopeType === 'ExplicitSettlements' ? form.settlements : null
  }
}

async function runPreview() {
  previewing.value = true
  errorMessage.value = null
  preview.value = null
  try {
    preview.value = await revaluationRunsApi.preview(buildRequest())
  } catch {
    errorMessage.value = 'Failed to Preview Revaluation Run. Check that the Fiscal Period is Open and the Scope is valid.'
  } finally {
    previewing.value = false
  }
}

async function createRun() {
  if (!form.exchangeGainAccountId || !form.exchangeLossAccountId) {
    errorMessage.value = 'Select both the Exchange Gain Account and the Exchange Loss Account before creating a Draft Run.'
    return
  }
  creating.value = true
  errorMessage.value = null
  try {
    const id = await revaluationRunsApi.create({
      ...buildRequest(),
      exchangeGainAccountId: form.exchangeGainAccountId,
      exchangeLossAccountId: form.exchangeLossAccountId
    })
    router.push({ name: 'finance-revaluation-run-detail', params: { id } })
  } catch {
    errorMessage.value = 'Failed to create Revaluation Run from this Preview.'
  } finally {
    creating.value = false
  }
}

function outcomeSeverity(outcome: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Posted':
      return 'success'
    case 'Eligible':
      return 'info'
    case 'Skipped':
      return 'warn'
    case 'Failed':
      return 'danger'
    default:
      return 'secondary'
  }
}

function differenceSeverity(outcome: string): 'success' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Gain':
      return 'success'
    case 'Loss':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(() => {
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div class="revaluation-preview">
    <h1>Preview Revaluation Run</h1>
    <p class="revaluation-preview__hint">
      A Preview is a dry run with zero side effects - nothing is persisted until "Create Draft" turns it into
      a Draft Revaluation Run. Every candidate is shown as Eligible or Skipped, each with an explicit reason.
    </p>

    <p v-if="errorMessage" class="revaluation-preview__error">{{ errorMessage }}</p>

    <div class="revaluation-preview__field">
      <label for="differenceType">Difference Type</label>
      <Select id="differenceType" v-model="form.differenceType" :options="EXCHANGE_DIFFERENCE_TYPES" />
    </div>

    <div class="revaluation-preview__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="form.fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select an Open Fiscal Period"
      />
    </div>

    <div class="revaluation-preview__field">
      <label for="revaluationDate">Revaluation Date</label>
      <DatePicker id="revaluationDate" v-model="form.revaluationDateInput" showIcon />
    </div>

    <div class="revaluation-preview__field">
      <label for="scopeType">Scope</label>
      <Select id="scopeType" v-model="form.scopeType" :options="REVALUATION_SCOPE_TYPES" />
    </div>

    <div v-if="form.scopeType === 'Currency'" class="revaluation-preview__field">
      <label for="scopeCurrencyId">Currency</label>
      <Select
        id="scopeCurrencyId" v-model="form.scopeCurrencyId" :options="currencyOptions" optionLabel="label"
        optionValue="value" filter placeholder="Select a Currency"
      />
    </div>

    <div v-if="form.scopeType === 'ExplicitAccounts'" class="revaluation-preview__field">
      <label for="scopeAccountIds">Foreign Currency Accounts</label>
      <MultiSelect
        id="scopeAccountIds" v-model="form.scopeAccountIds" :options="foreignCurrencyAccountOptions" optionLabel="label"
        optionValue="value" filter placeholder="Select Foreign Currency Accounts" display="chip"
      />
    </div>

    <div v-if="form.scopeType === 'ExplicitSettlements'" class="revaluation-preview__settlements">
      <label>Settlements</label>
      <div v-for="(settlement, index) in form.settlements" :key="index" class="revaluation-preview__settlement-row">
        <Select v-model="settlement.settlementSourceType" :options="SETTLEMENT_SOURCE_TYPES" placeholder="Source Type" />
        <InputText v-model="settlement.settlementReferenceId" placeholder="Settlement Reference Id" />
        <DatePicker
          :model-value="new Date(settlement.bookingRateDate)" showIcon
          @update:model-value="(d) => (settlement.bookingRateDate = toIsoDate(d instanceof Date ? d : null))"
        />
        <Button icon="pi pi-trash" text severity="danger" @click="removeSettlement(index)" />
      </div>
      <Button label="Add Settlement" icon="pi pi-plus" text @click="addSettlement" />
    </div>

    <div class="revaluation-preview__actions">
      <Button
        v-if="auth.hasPermission('Finance.RevaluationRun.Preview')" label="Preview" :loading="previewing"
        @click="runPreview"
      />
    </div>

    <template v-if="preview">
      <h2>Preview Result</h2>
      <p class="revaluation-preview__totals">
        Eligible: {{ preview.eligibleCount }} · Skipped: {{ preview.skippedCount }} · Total Gain:
        {{ preview.totalExchangeGain }} · Total Loss: {{ preview.totalExchangeLoss }}
      </p>

      <DataTable :value="preview.lines" dataKey="accountId">
        <Column field="accountCode" header="Account Code" />
        <Column field="accountName" header="Account Name" />
        <Column field="accountGroup" header="Group" />
        <Column field="currencyId" header="Currency" />
        <Column field="foreignCurrencyAmount" header="FC Amount" />
        <Column field="previousRate" header="Previous Rate" />
        <Column field="revaluationRate" header="Revaluation Rate" />
        <Column field="carryingFunctionalAmount" header="Carrying" />
        <Column field="revaluedFunctionalAmount" header="Revalued" />
        <Column field="exchangeDifferenceAmount" header="Difference" />
        <Column header="Gain / Loss">
          <template #body="{ data }">
            <Tag :value="data.differenceOutcome" :severity="differenceSeverity(data.differenceOutcome)" />
          </template>
        </Column>
        <Column header="Outcome">
          <template #body="{ data }">
            <Tag :value="data.outcome" :severity="outcomeSeverity(data.outcome)" />
          </template>
        </Column>
        <Column header="Reason">
          <template #body="{ data }">{{ data.skipReason ?? data.failureReason ?? '-' }}</template>
        </Column>
      </DataTable>

      <template v-if="auth.hasPermission('Finance.RevaluationRun.Create')">
        <h2>Create Draft Run</h2>
        <div class="revaluation-preview__field">
          <label for="exchangeGainAccountId">Exchange Gain Account</label>
          <Select
            id="exchangeGainAccountId" v-model="form.exchangeGainAccountId" :options="accountOptions" optionLabel="label"
            optionValue="value" filter placeholder="Select the Exchange Gain Account"
          />
        </div>
        <div class="revaluation-preview__field">
          <label for="exchangeLossAccountId">Exchange Loss Account</label>
          <Select
            id="exchangeLossAccountId" v-model="form.exchangeLossAccountId" :options="accountOptions" optionLabel="label"
            optionValue="value" filter placeholder="Select the Exchange Loss Account"
          />
        </div>
        <Button label="Create Draft" severity="success" :loading="creating" @click="createRun" />
      </template>
    </template>
  </div>
</template>

<style scoped>
.revaluation-preview {
  max-width: 60rem;
}
.revaluation-preview__hint {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 1rem;
}
.revaluation-preview__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.revaluation-preview__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.revaluation-preview__settlements {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0.75rem;
}
.revaluation-preview__settlement-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
}
.revaluation-preview__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.revaluation-preview__totals {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 0.75rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
