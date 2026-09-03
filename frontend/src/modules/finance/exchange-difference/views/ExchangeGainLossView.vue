<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Select from 'primevue/select'
import { exchangeDifferenceReportsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import type { ExchangeGainLossDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Exchange Gain / Loss - realized vs unrealized totals for a Fiscal Period, by currency
 * (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Reporting Requirements #3). Computed
 * from Posted, not-Reversed RevaluationResult rows only. Read-only; every total is computed by the backend.
 */

const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const fiscalPeriodId = ref('')
const gainLoss = ref<ExchangeGainLossDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

async function load() {
  if (!fiscalPeriodId.value || !auth.hasPermission('Finance.ExchangeGainLoss.Read')) return
  loading.value = true
  errorMessage.value = null
  try {
    gainLoss.value = await exchangeDifferenceReportsApi.getExchangeGainLoss(fiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load Exchange Gain / Loss for this Fiscal Period.'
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
  <div class="exchange-gain-loss">
    <h1>Exchange Gain / Loss</h1>
    <p class="exchange-gain-loss__hint">
      Realized and unrealized exchange difference totals for the selected Fiscal Period, computed from
      Posted, not-Reversed Revaluation Results only.
    </p>

    <p v-if="errorMessage" class="exchange-gain-loss__error">{{ errorMessage }}</p>

    <div class="exchange-gain-loss__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period"
      />
    </div>

    <template v-if="gainLoss">
      <dl class="exchange-gain-loss__summary">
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

      <h2>By Currency</h2>
      <DataTable :value="gainLoss.byCurrency" :loading="loading" dataKey="currencyId">
        <Column field="currencyId" header="Currency" />
        <Column field="realizedGain" header="Realized Gain" />
        <Column field="realizedLoss" header="Realized Loss" />
        <Column field="unrealizedGain" header="Unrealized Gain" />
        <Column field="unrealizedLoss" header="Unrealized Loss" />
        <Column field="netExchangeDifference" header="Net" />
      </DataTable>
    </template>
  </div>
</template>

<style scoped>
.exchange-gain-loss__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.exchange-gain-loss__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.exchange-gain-loss__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 1rem;
  max-width: 24rem;
}
.exchange-gain-loss__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0 2rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
