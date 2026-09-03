<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Select from 'primevue/select'
import { exchangeDifferenceReportsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import type { ExchangeGainLossDto, ForeignCurrencyBalanceReportDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Exchange Difference Dashboard - the entry point into every other view in this module
 * (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, UI Design). Read-only: a gain/loss
 * summary and a currency-exposure summary for the selected Fiscal Period, both computed entirely by the
 * backend. No number here is derived client-side.
 */

const router = useRouter()
const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const fiscalPeriodId = ref('')

const gainLoss = ref<ExchangeGainLossDto | null>(null)
const balances = ref<ForeignCurrencyBalanceReportDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

async function load() {
  if (!fiscalPeriodId.value) return
  loading.value = true
  errorMessage.value = null
  try {
    const [gl, fcb] = await Promise.all([
      auth.hasPermission('Finance.ExchangeGainLoss.Read') ? exchangeDifferenceReportsApi.getExchangeGainLoss(fiscalPeriodId.value) : null,
      auth.hasPermission('Finance.ForeignCurrencyBalance.Read')
        ? exchangeDifferenceReportsApi.getForeignCurrencyBalances(fiscalPeriodId.value, todayIso())
        : null
    ])
    gainLoss.value = gl
    balances.value = fcb
  } catch {
    errorMessage.value = 'Failed to load the Exchange Difference dashboard for this Fiscal Period.'
  } finally {
    loading.value = false
  }
}

watch(fiscalPeriodId, load)

onMounted(async () => {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
  const openPeriod = result.items.flatMap((y) => y.periods).find((p) => p.status === 'Open')
  if (openPeriod) fiscalPeriodId.value = openPeriod.id
})
</script>

<template>
  <div class="exchange-difference-dashboard">
    <h1>Exchange Difference Management</h1>
    <p class="exchange-difference-dashboard__hint">
      Foreign Currency Revaluation and realized/unrealized exchange difference recognition. A Revaluation Run
      is always previewed first (a dry run with zero side effects), then persisted as Draft, then Submitted
      for approval - approval posts exactly one consolidated Voucher for the whole Run.
    </p>

    <p v-if="errorMessage" class="exchange-difference-dashboard__error">{{ errorMessage }}</p>

    <div class="exchange-difference-dashboard__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period"
      />
    </div>

    <nav class="exchange-difference-dashboard__links">
      <router-link :to="{ name: 'finance-foreign-currency-balances' }">Foreign Currency Balances</router-link>
      <router-link
        v-if="auth.hasPermission('Finance.RevaluationRun.Preview')"
        :to="{ name: 'finance-revaluation-run-preview' }"
      >
        Preview / New Revaluation Run
      </router-link>
      <router-link :to="{ name: 'finance-revaluation-runs' }">Revaluation Run History</router-link>
      <router-link :to="{ name: 'finance-exchange-gain-loss' }">Exchange Gain / Loss</router-link>
    </nav>

    <template v-if="gainLoss">
      <h2>Exchange Gain / Loss Summary</h2>
      <dl class="exchange-difference-dashboard__summary">
        <dt>Realized Gain</dt>
        <dd>{{ gainLoss.realizedGain }}</dd>
        <dt>Realized Loss</dt>
        <dd>{{ gainLoss.realizedLoss }}</dd>
        <dt>Unrealized Gain</dt>
        <dd>{{ gainLoss.unrealizedGain }}</dd>
        <dt>Unrealized Loss</dt>
        <dd>{{ gainLoss.unrealizedLoss }}</dd>
        <dt>Net Exchange Difference</dt>
        <dd>{{ gainLoss.netExchangeDifference }}</dd>
      </dl>
    </template>

    <template v-if="balances">
      <h2>Currency Exposure (as of today)</h2>
      <DataTable :value="balances.exposureByCurrency" :loading="loading" dataKey="currencyId">
        <Column field="currencyId" header="Currency" />
        <Column field="accountCount" header="Accounts" />
        <Column field="totalForeignCurrencyAmount" header="Total FC Amount" />
        <Column field="totalCarryingFunctionalAmount" header="Carrying (Functional)" />
        <Column field="totalRevaluedFunctionalAmount" header="Revalued (Functional)" />
        <Column field="totalUnrealizedExchangeDifference" header="Unrealized Exposure" />
      </DataTable>
    </template>
  </div>
</template>

<style scoped>
.exchange-difference-dashboard__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.exchange-difference-dashboard__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.exchange-difference-dashboard__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 1rem;
  max-width: 24rem;
}
.exchange-difference-dashboard__links {
  display: flex;
  gap: 1.25rem;
  flex-wrap: wrap;
  margin-bottom: 1.5rem;
}
.exchange-difference-dashboard__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0 2rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
