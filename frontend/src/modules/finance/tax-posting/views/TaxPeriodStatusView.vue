<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import Select from 'primevue/select'
import Tag from 'primevue/tag'
import { taxPostingsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import type { TaxPeriodStatusDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Tax Period Status - a thin read over the existing Financial Closing FiscalPeriod
 * (docs/specifications/usecases/finance/TaxPosting.md). "Tax Period" is not a new concept; this screen never
 * duplicates Financial Closing's own period control.
 */

const fiscalYears = ref<FiscalYearDto[]>([])
const fiscalPeriodId = ref('')
const status = ref<TaxPeriodStatusDto | null>(null)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

async function load() {
  if (!fiscalPeriodId.value) return
  errorMessage.value = null
  try {
    status.value = await taxPostingsApi.getTaxPeriodStatus(fiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load the Tax Period Status.'
  }
}

watch(fiscalPeriodId, load)

onMounted(async () => {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
})
</script>

<template>
  <div class="tax-period-status">
    <h1>Tax Period Status</h1>
    <p v-if="errorMessage" class="tax-period-status__error">{{ errorMessage }}</p>

    <div class="tax-period-status__field">
      <label for="fiscalPeriodId">Fiscal Period</label>
      <Select
        id="fiscalPeriodId" v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
        filter placeholder="Select a Fiscal Period"
      />
    </div>

    <dl v-if="status" class="tax-period-status__summary">
      <dt>Status</dt>
      <dd><Tag :value="status.periodStatus" :severity="status.isOpen ? 'success' : 'danger'" /></dd>
      <dt>Open for Tax Posting</dt>
      <dd>{{ status.isOpen ? 'Yes' : 'No - closed-period protection rejects any Tax Posting into this Period' }}</dd>
    </dl>
  </div>
</template>

<style scoped>
.tax-period-status__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-period-status__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  max-width: 24rem;
  margin-bottom: 1rem;
}
.tax-period-status__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  max-width: 40rem;
}
</style>
