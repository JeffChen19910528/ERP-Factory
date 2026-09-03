<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import Tag from 'primevue/tag'
import { taxPostingsApi, taxSettlementsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { useAuthStore } from '../../../../stores/auth'
import type { TaxPeriodStatusDto, TaxSettlementStatusDto } from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'

/**
 * Tax Posting Dashboard - the entry point into every other view in this module
 * (docs/specifications/usecases/finance/TaxPosting.md, UI Design). Read-only: the selected Fiscal Period's own
 * open/closed status and, once a Tax Profile is entered, its Settlement status. No tax math is ever performed
 * client-side - every amount here is computed entirely by the backend.
 */

const auth = useAuthStore()

const fiscalYears = ref<FiscalYearDto[]>([])
const fiscalPeriodId = ref('')
const taxProfileId = ref('')

const periodStatus = ref<TaxPeriodStatusDto | null>(null)
const settlementStatus = ref<TaxSettlementStatusDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods.map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

async function loadPeriodStatus() {
  if (!fiscalPeriodId.value) return
  try {
    periodStatus.value = await taxPostingsApi.getTaxPeriodStatus(fiscalPeriodId.value)
  } catch {
    errorMessage.value = 'Failed to load the Tax Period Status.'
  }
}

async function loadSettlementStatus() {
  settlementStatus.value = null
  if (!fiscalPeriodId.value || !taxProfileId.value) return
  loading.value = true
  try {
    settlementStatus.value = await taxSettlementsApi.getStatus(fiscalPeriodId.value, taxProfileId.value)
  } catch {
    errorMessage.value = 'Failed to load the Tax Settlement Status.'
  } finally {
    loading.value = false
  }
}

watch(fiscalPeriodId, () => {
  loadPeriodStatus()
  loadSettlementStatus()
})
watch(taxProfileId, loadSettlementStatus)

onMounted(async () => {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
  const openPeriod = result.items.flatMap((y) => y.periods).find((p) => p.status === 'Open')
  if (openPeriod) fiscalPeriodId.value = openPeriod.id
})
</script>

<template>
  <div class="tax-posting-dashboard">
    <h1>Tax Posting</h1>
    <p class="tax-posting-dashboard__hint">
      Tax accounting and posting on top of the existing Tax master data and Finance posting pipeline - Input
      Tax (reclaimable) and Output Tax (payable) are posted automatically when a Supplier/Customer Invoice with
      a taxed Line is Approved, always through a real Voucher, never directly against the General Ledger.
    </p>

    <p v-if="errorMessage" class="tax-posting-dashboard__error">{{ errorMessage }}</p>

    <div class="tax-posting-dashboard__fields">
      <div class="tax-posting-dashboard__field">
        <label for="fiscalPeriodId">Fiscal Period</label>
        <Select
          id="fiscalPeriodId" v-model="fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
          filter placeholder="Select a Fiscal Period"
        />
      </div>
      <div class="tax-posting-dashboard__field">
        <label for="taxProfileId">Tax Profile Id (for Settlement Status)</label>
        <InputText id="taxProfileId" v-model="taxProfileId" placeholder="Tax Profile Id" />
      </div>
    </div>

    <nav class="tax-posting-dashboard__links">
      <router-link v-if="auth.hasPermission('Finance.TaxPosting.Preview')" :to="{ name: 'finance-tax-posting-preview' }">
        Preview / Post Tax
      </router-link>
      <router-link :to="{ name: 'finance-tax-postings' }">Tax Posting History</router-link>
      <router-link v-if="auth.hasPermission('Finance.TaxPosting.Adjust')" :to="{ name: 'finance-tax-posting-adjustment' }">
        Tax Adjustment
      </router-link>
      <router-link :to="{ name: 'finance-tax-account-mappings' }">Tax Account Mappings</router-link>
    </nav>

    <template v-if="periodStatus">
      <h2>Tax Period Status</h2>
      <p>
        Fiscal Period <strong>{{ periodStatus.fiscalPeriodId }}</strong> is
        <Tag :value="periodStatus.periodStatus" :severity="periodStatus.isOpen ? 'success' : 'danger'" />
        - reuses Financial Closing's own Fiscal Period, never a separate Tax Period concept.
      </p>
    </template>

    <template v-if="settlementStatus">
      <h2>Tax Settlement Status</h2>
      <dl v-if="settlementStatus.hasSettlement" class="tax-posting-dashboard__summary">
        <dt>Settlement</dt>
        <dd><Tag :value="settlementStatus.status ?? ''" /></dd>
        <dt>Total Input Tax</dt>
        <dd>{{ settlementStatus.totalInputTax }}</dd>
        <dt>Total Output Tax</dt>
        <dd>{{ settlementStatus.totalOutputTax }}</dd>
        <dt>Net Amount</dt>
        <dd>{{ settlementStatus.netAmount }}</dd>
      </dl>
      <p v-else>No Tax Settlement exists yet for this Fiscal Period / Tax Profile.</p>
      <router-link
        v-if="auth.hasPermission('Finance.TaxSettlement.Create')"
        :to="{ name: 'finance-tax-settlement-status', query: { fiscalPeriodId, taxProfileId } }"
      >
        Manage Tax Settlement
      </router-link>
    </template>
  </div>
</template>

<style scoped>
.tax-posting-dashboard__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.tax-posting-dashboard__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-posting-dashboard__fields {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 1rem;
}
.tax-posting-dashboard__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  max-width: 24rem;
}
.tax-posting-dashboard__links {
  display: flex;
  gap: 1.25rem;
  flex-wrap: wrap;
  margin-bottom: 1.5rem;
}
.tax-posting-dashboard__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0 2rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
