<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { exchangeDifferenceReportsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import type { ForeignCurrencyBalanceReportDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Foreign Currency Balance / Currency Exposure view - GetForeignCurrencyBalancesQuery, per Account: FC
 * amount, previous rate, rate at the requested date, carrying vs revalued functional amount, and the
 * resulting unrealized exposure (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md,
 * Reporting Requirements #2). Read-only; every figure is computed by the backend from the same calculation
 * the Revaluation Preview uses, so the two can never disagree.
 */

const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const report = ref<ForeignCurrencyBalanceReportDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

const filters = reactive({
  fiscalPeriodId: '',
  asOfDateInput: new Date(),
  currencyId: ''
})

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

function outcomeSeverity(outcome: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Gain':
      return 'success'
    case 'Loss':
      return 'danger'
    default:
      return 'secondary'
  }
}

async function load() {
  if (!filters.fiscalPeriodId || !auth.hasPermission('Finance.ForeignCurrencyBalance.Read')) return
  loading.value = true
  errorMessage.value = null
  try {
    const asOfDate = filters.asOfDateInput ? filters.asOfDateInput.toISOString().slice(0, 10) : todayIso()
    report.value = await exchangeDifferenceReportsApi.getForeignCurrencyBalances(
      filters.fiscalPeriodId,
      asOfDate,
      filters.currencyId || null
    )
  } catch {
    errorMessage.value = 'Failed to load Foreign Currency Balances for this Fiscal Period.'
  } finally {
    loading.value = false
  }
}

watch(() => filters.fiscalPeriodId, load)

onMounted(async () => {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
  const openPeriod = result.items.flatMap((y) => y.periods).find((p) => p.status === 'Open')
  if (openPeriod) filters.fiscalPeriodId = openPeriod.id
})
</script>

<template>
  <div class="foreign-currency-balance">
    <h1>Foreign Currency Balances</h1>
    <p class="foreign-currency-balance__hint">
      Every foreign-currency-denominated Account's current balance, its previously-carried rate, and its
      restated value at the requested rate date. This is a read-only exposure view - use Preview / New
      Revaluation Run to actually post an unrealized restatement.
    </p>

    <p v-if="errorMessage" class="foreign-currency-balance__error">{{ errorMessage }}</p>

    <div class="foreign-currency-balance__filters">
      <div class="foreign-currency-balance__field">
        <label for="fiscalPeriodId">Fiscal Period</label>
        <Select
          id="fiscalPeriodId" v-model="filters.fiscalPeriodId" :options="periodOptions" optionLabel="label"
          optionValue="value" filter placeholder="Select a Fiscal Period"
        />
      </div>
      <div class="foreign-currency-balance__field">
        <label for="asOfDate">As Of Date</label>
        <DatePicker id="asOfDate" v-model="filters.asOfDateInput" showIcon @date-select="load" />
      </div>
      <div class="foreign-currency-balance__field">
        <label for="currencyId">Currency Id (optional filter)</label>
        <InputText id="currencyId" v-model="filters.currencyId" placeholder="Filter by Currency Id" @change="load" />
      </div>
    </div>

    <template v-if="report">
      <h2>Exposure by Currency</h2>
      <DataTable :value="report.exposureByCurrency" :loading="loading" dataKey="currencyId">
        <Column field="currencyId" header="Currency" />
        <Column field="accountCount" header="Accounts" />
        <Column field="totalForeignCurrencyAmount" header="Total FC Amount" />
        <Column field="totalCarryingFunctionalAmount" header="Carrying (Functional)" />
        <Column field="totalRevaluedFunctionalAmount" header="Revalued (Functional)" />
        <Column field="totalUnrealizedExchangeDifference" header="Unrealized Exposure" />
      </DataTable>

      <h2>Balances by Account</h2>
      <DataTable :value="report.balances" :loading="loading" dataKey="accountId">
        <Column header="Account">
          <template #body="{ data }">
            <router-link :to="`/finance/accounts`">{{ data.accountCode }} - {{ data.accountName }}</router-link>
          </template>
        </Column>
        <Column field="accountGroup" header="Group" />
        <Column field="currencyId" header="Currency" />
        <Column field="foreignCurrencyAmount" header="FC Amount" />
        <Column field="previousRate" header="Previous Rate" />
        <Column field="rateAsOfDate" header="Rate As Of Date" />
        <Column field="carryingFunctionalAmount" header="Carrying (Functional)" />
        <Column field="revaluedFunctionalAmount" header="Revalued (Functional)" />
        <Column field="unrealizedExchangeDifference" header="Unrealized Difference" />
        <Column header="Outcome">
          <template #body="{ data }">
            <Tag :value="data.differenceOutcome" :severity="outcomeSeverity(data.differenceOutcome)" />
          </template>
        </Column>
        <Column header="Already Revalued">
          <template #body="{ data }">
            <Tag :value="data.alreadyRevaluedForPeriod ? 'Yes' : 'No'" :severity="data.alreadyRevaluedForPeriod ? 'success' : 'secondary'" />
          </template>
        </Column>
        <Column header="Note">
          <template #body="{ data }">{{ data.unavailableReason ?? '-' }}</template>
        </Column>
      </DataTable>
    </template>
  </div>
</template>

<style scoped>
.foreign-currency-balance__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.foreign-currency-balance__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.foreign-currency-balance__filters {
  display: flex;
  gap: 1.5rem;
  flex-wrap: wrap;
  margin-bottom: 1rem;
}
.foreign-currency-balance__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
