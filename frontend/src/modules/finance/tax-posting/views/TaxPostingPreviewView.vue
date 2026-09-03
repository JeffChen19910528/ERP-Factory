<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import Select from 'primevue/select'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { taxPostingsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { TAX_DIRECTIONS, type TaxDirection, type TaxPostingPreviewDto } from '../types'

/**
 * Tax Posting Preview - a read-only, zero-side-effect calculation (Tax Rate lookup + Tax Amount) for a given
 * source transaction, before committing to Post (docs/specifications/usecases/finance/TaxPosting.md). Posting
 * itself creates the real accounting Voucher through the existing Voucher/Journal pipeline.
 */

const router = useRouter()
const auth = useAuthStore()

const direction = ref<TaxDirection>('Input')
const sourceReferenceType = ref('Finance.SupplierInvoice')
const sourceReferenceId = ref('')
const taxProfileId = ref('')
const taxableAmount = ref<number>(0)
const contraAccountId = ref('')
const fiscalPeriodId = ref('')
const postingDate = ref<Date>(new Date())
const description = ref('')

const preview = ref<TaxPostingPreviewDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function runPreview() {
  errorMessage.value = null
  preview.value = null
  loading.value = true
  try {
    preview.value = await taxPostingsApi.preview({
      direction: direction.value,
      sourceReferenceType: sourceReferenceType.value,
      sourceReferenceId: sourceReferenceId.value,
      taxProfileId: taxProfileId.value || null,
      taxableAmount: taxableAmount.value,
      currencyId: null,
      fiscalPeriodId: fiscalPeriodId.value,
      postingDate: toIsoDate(postingDate.value)
    })
  } catch {
    errorMessage.value = 'Failed to compute the Tax Posting preview.'
  } finally {
    loading.value = false
  }
}

async function postTax() {
  errorMessage.value = null
  loading.value = true
  try {
    const id = await taxPostingsApi.post({
      direction: direction.value,
      sourceReferenceType: sourceReferenceType.value,
      sourceReferenceId: sourceReferenceId.value,
      taxProfileId: taxProfileId.value || null,
      taxableAmount: taxableAmount.value,
      contraAccountId: contraAccountId.value,
      currencyId: null,
      fiscalPeriodId: fiscalPeriodId.value,
      postingDate: toIsoDate(postingDate.value),
      description: description.value || null
    })
    router.push({ name: 'finance-tax-postings', query: { highlight: id } })
  } catch {
    errorMessage.value = 'Failed to post this Tax Posting.'
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <div class="tax-posting-preview">
    <h1>Tax Posting Preview</h1>
    <p v-if="errorMessage" class="tax-posting-preview__error">{{ errorMessage }}</p>

    <div class="tax-posting-preview__form">
      <div class="tax-posting-preview__field">
        <label for="direction">Direction</label>
        <Select id="direction" v-model="direction" :options="TAX_DIRECTIONS" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="sourceReferenceType">Source Reference Type</label>
        <InputText id="sourceReferenceType" v-model="sourceReferenceType" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="sourceReferenceId">Source Reference Id</label>
        <InputText id="sourceReferenceId" v-model="sourceReferenceId" placeholder="Supplier/Customer Invoice Line Id" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="taxProfileId">Tax Profile Id (blank = Exempt)</label>
        <InputText id="taxProfileId" v-model="taxProfileId" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="taxableAmount">Taxable Amount</label>
        <InputNumber id="taxableAmount" v-model="taxableAmount" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="contraAccountId">Contra Account Id (the source Line's own Account)</label>
        <InputText id="contraAccountId" v-model="contraAccountId" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="fiscalPeriodId">Fiscal Period Id</label>
        <InputText id="fiscalPeriodId" v-model="fiscalPeriodId" />
      </div>
      <div class="tax-posting-preview__field">
        <label for="postingDate">Posting Date</label>
        <DatePicker id="postingDate" v-model="postingDate" dateFormat="yy-mm-dd" />
      </div>
      <div class="tax-posting-preview__field tax-posting-preview__field--wide">
        <label for="description">Description</label>
        <InputText id="description" v-model="description" />
      </div>
    </div>

    <div class="tax-posting-preview__actions">
      <Button label="Preview" :loading="loading" @click="runPreview" />
      <Button
        v-if="auth.hasPermission('Finance.TaxPosting.Post')" label="Post" severity="success" :loading="loading"
        :disabled="!preview || preview.isExempt" @click="postTax"
      />
    </div>

    <template v-if="preview">
      <h2>Preview Result</h2>
      <dl class="tax-posting-preview__summary">
        <dt>Outcome</dt>
        <dd>
          <Tag v-if="preview.isExempt" value="Exempt" severity="warn" />
          <Tag v-else-if="preview.alreadyPosted" value="Already Posted" severity="info" />
          <Tag v-else value="Will Post" severity="success" />
        </dd>
        <dt v-if="preview.exemptReason">Exempt Reason</dt>
        <dd v-if="preview.exemptReason">{{ preview.exemptReason }}</dd>
        <dt>Tax Rate</dt>
        <dd>{{ preview.taxRate }}%</dd>
        <dt>Taxable Amount</dt>
        <dd>{{ preview.taxableAmount }}</dd>
        <dt>Tax Amount</dt>
        <dd>{{ preview.taxAmount }}</dd>
        <dt>Tax Account Id</dt>
        <dd>{{ preview.taxAccountId ?? '(none - configure a Tax Account Mapping)' }}</dd>
        <dt>Idempotency Key</dt>
        <dd>{{ preview.expectedIdempotencyKey }}</dd>
      </dl>
    </template>
  </div>
</template>

<style scoped>
.tax-posting-preview__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-posting-preview__form {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1rem;
  max-width: 60rem;
  margin-bottom: 1rem;
}
.tax-posting-preview__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
.tax-posting-preview__field--wide {
  grid-column: 1 / -1;
}
.tax-posting-preview__actions {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1.5rem;
}
.tax-posting-preview__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  max-width: 40rem;
}
h2 {
  margin-top: 1.5rem;
}
</style>
