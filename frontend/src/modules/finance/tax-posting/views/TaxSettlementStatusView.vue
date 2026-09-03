<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { taxSettlementsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { TaxSettlementDto, TaxSettlementPreviewDto } from '../types'

/**
 * Tax Settlement Status - the periodic net settlement of accumulated Input Tax against Output Tax for one Tax
 * Profile in one Fiscal Period (docs/specifications/usecases/finance/TaxPosting.md). Preview shows what WOULD
 * settle (no side effects); Create persists a Draft Settlement and claims those postings; Settle posts the one
 * consolidated Voucher that clears the accumulated Tax Accounts.
 */

const route = useRoute()
const auth = useAuthStore()

const fiscalPeriodId = ref((route.query.fiscalPeriodId as string) ?? '')
const taxProfileId = ref((route.query.taxProfileId as string) ?? '')
const clearingAccountId = ref('')
const settlementDate = ref<Date>(new Date())

const preview = ref<TaxSettlementPreviewDto | null>(null)
const settlement = ref<TaxSettlementDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

async function loadPreview() {
  if (!fiscalPeriodId.value || !taxProfileId.value) return
  errorMessage.value = null
  loading.value = true
  try {
    preview.value = await taxSettlementsApi.preview(fiscalPeriodId.value, taxProfileId.value)
  } catch {
    errorMessage.value = 'Failed to preview the Tax Settlement.'
  } finally {
    loading.value = false
  }
}

async function createSettlement() {
  loading.value = true
  try {
    const id = await taxSettlementsApi.create({
      fiscalPeriodId: fiscalPeriodId.value,
      taxProfileId: taxProfileId.value,
      settlementDate: settlementDate.value.toISOString().slice(0, 10),
      clearingAccountId: clearingAccountId.value
    })
    settlement.value = await taxSettlementsApi.getById(id)
  } catch {
    errorMessage.value = 'Failed to create this Tax Settlement.'
  } finally {
    loading.value = false
  }
}

async function settleIt() {
  if (!settlement.value) return
  loading.value = true
  try {
    await taxSettlementsApi.settle(settlement.value.id)
    settlement.value = await taxSettlementsApi.getById(settlement.value.id)
  } catch {
    errorMessage.value = 'Failed to settle this Tax Settlement.'
  } finally {
    loading.value = false
  }
}

onMounted(loadPreview)
</script>

<template>
  <div class="tax-settlement-status">
    <h1>Tax Settlement</h1>
    <p v-if="errorMessage" class="tax-settlement-status__error">{{ errorMessage }}</p>

    <div class="tax-settlement-status__form">
      <div class="tax-settlement-status__field">
        <label for="fiscalPeriodId">Fiscal Period Id</label>
        <InputText id="fiscalPeriodId" v-model="fiscalPeriodId" @change="loadPreview" />
      </div>
      <div class="tax-settlement-status__field">
        <label for="taxProfileId">Tax Profile Id</label>
        <InputText id="taxProfileId" v-model="taxProfileId" @change="loadPreview" />
      </div>
      <div class="tax-settlement-status__field">
        <label for="clearingAccountId">Clearing Account Id</label>
        <InputText id="clearingAccountId" v-model="clearingAccountId" />
      </div>
      <div class="tax-settlement-status__field">
        <label for="settlementDate">Settlement Date</label>
        <DatePicker id="settlementDate" v-model="settlementDate" dateFormat="yy-mm-dd" />
      </div>
    </div>

    <template v-if="preview">
      <h2>Preview</h2>
      <dl class="tax-settlement-status__summary">
        <dt>Total Input Tax</dt>
        <dd>{{ preview.totalInputTax }}</dd>
        <dt>Total Output Tax</dt>
        <dd>{{ preview.totalOutputTax }}</dd>
        <dt>Net Amount</dt>
        <dd>{{ preview.netAmount }} ({{ preview.netAmount >= 0 ? 'payable' : 'refundable' }})</dd>
        <dt>Eligible Postings</dt>
        <dd>{{ preview.eligibleTaxPostingIds.length }}</dd>
      </dl>
      <Button
        v-if="auth.hasPermission('Finance.TaxSettlement.Create') && !settlement" label="Create Settlement" :loading="loading"
        :disabled="preview.eligibleTaxPostingIds.length === 0" @click="createSettlement"
      />
    </template>

    <template v-if="settlement">
      <h2>Settlement {{ settlement.settlementNumber }}</h2>
      <dl class="tax-settlement-status__summary">
        <dt>Status</dt>
        <dd><Tag :value="settlement.status" :severity="settlement.status === 'Settled' ? 'success' : 'warn'" /></dd>
        <dt>Net Amount</dt>
        <dd>{{ settlement.netAmount }}</dd>
        <dt>Voucher Id</dt>
        <dd>{{ settlement.voucherId ?? '-' }}</dd>
      </dl>
      <Button
        v-if="auth.hasPermission('Finance.TaxSettlement.Settle') && settlement.status === 'Draft'" label="Settle" severity="success"
        :loading="loading" @click="settleIt"
      />
    </template>
  </div>
</template>

<style scoped>
.tax-settlement-status__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-settlement-status__form {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1rem;
  max-width: 50rem;
  margin-bottom: 1rem;
}
.tax-settlement-status__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
.tax-settlement-status__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  max-width: 40rem;
  margin: 1rem 0 1.5rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
