<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Textarea from 'primevue/textarea'
import Button from 'primevue/button'
import { taxPostingsApi } from '../api'

/**
 * Tax Adjustment - creates a new, explicitly auditable Tax Posting linked to an already-Posted one
 * (docs/specifications/usecases/finance/TaxPosting.md). A positive amount increases the tax previously
 * posted; a negative amount decreases it. Never mutates the original posting.
 */

const router = useRouter()

const originalTaxPostingId = ref('')
const adjustmentTaxAmount = ref<number>(0)
const contraAccountId = ref('')
const fiscalPeriodId = ref('')
const postingDate = ref<Date>(new Date())
const reason = ref('')

const loading = ref(false)
const errorMessage = ref<string | null>(null)

async function submit() {
  errorMessage.value = null
  loading.value = true
  try {
    const adjustmentId = await taxPostingsApi.adjust(originalTaxPostingId.value, {
      adjustmentSourceReferenceId: crypto.randomUUID(),
      adjustmentTaxAmount: adjustmentTaxAmount.value,
      contraAccountId: contraAccountId.value,
      fiscalPeriodId: fiscalPeriodId.value,
      postingDate: postingDate.value.toISOString().slice(0, 10),
      reason: reason.value
    })
    router.push({ name: 'finance-tax-postings', query: { highlight: adjustmentId } })
  } catch {
    errorMessage.value = 'Failed to create this Tax Adjustment.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="tax-adjustment">
    <h1>Tax Adjustment</h1>
    <p v-if="errorMessage" class="tax-adjustment__error">{{ errorMessage }}</p>

    <div class="tax-adjustment__form">
      <div class="tax-adjustment__field">
        <label for="originalTaxPostingId">Original Tax Posting Id</label>
        <InputText id="originalTaxPostingId" v-model="originalTaxPostingId" />
      </div>
      <div class="tax-adjustment__field">
        <label for="adjustmentTaxAmount">Adjustment Amount (negative = decrease)</label>
        <InputNumber id="adjustmentTaxAmount" v-model="adjustmentTaxAmount" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="tax-adjustment__field">
        <label for="contraAccountId">Contra Account Id</label>
        <InputText id="contraAccountId" v-model="contraAccountId" />
      </div>
      <div class="tax-adjustment__field">
        <label for="fiscalPeriodId">Fiscal Period Id (may differ from the original - it may already be closed)</label>
        <InputText id="fiscalPeriodId" v-model="fiscalPeriodId" />
      </div>
      <div class="tax-adjustment__field">
        <label for="postingDate">Posting Date</label>
        <DatePicker id="postingDate" v-model="postingDate" dateFormat="yy-mm-dd" />
      </div>
      <div class="tax-adjustment__field tax-adjustment__field--wide">
        <label for="reason">Reason</label>
        <Textarea id="reason" v-model="reason" rows="3" />
      </div>
    </div>

    <Button label="Adjust" severity="warn" :loading="loading" @click="submit" />
  </div>
</template>

<style scoped>
.tax-adjustment__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-adjustment__form {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1rem;
  max-width: 50rem;
  margin-bottom: 1rem;
}
.tax-adjustment__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
.tax-adjustment__field--wide {
  grid-column: 1 / -1;
}
</style>
