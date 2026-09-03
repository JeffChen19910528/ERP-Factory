<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DatePicker from 'primevue/datepicker'
import Textarea from 'primevue/textarea'
import Button from 'primevue/button'
import { taxPostingsApi } from '../api'
import type { TaxPostingDto } from '../types'

/**
 * Tax Posting Reversal - reverses a Posted Tax Posting through the pre-existing Voucher reversal mechanism
 * (docs/specifications/usecases/finance/TaxPosting.md). Never a delete, never an edit of the original Voucher.
 */

const route = useRoute()
const router = useRouter()

const id = route.params.id as string
const posting = ref<TaxPostingDto | null>(null)
const reversalPostingDate = ref<Date>(new Date())
const reversalReason = ref('')
const loading = ref(false)
const errorMessage = ref<string | null>(null)

async function submit() {
  errorMessage.value = null
  loading.value = true
  try {
    await taxPostingsApi.reverse(id, {
      reversalReason: reversalReason.value,
      reversalPostingDate: reversalPostingDate.value.toISOString().slice(0, 10)
    })
    router.push({ name: 'finance-tax-postings' })
  } catch {
    errorMessage.value = 'Failed to reverse this Tax Posting.'
  } finally {
    loading.value = false
  }
}

onMounted(async () => {
  posting.value = await taxPostingsApi.getById(id)
})
</script>

<template>
  <div class="tax-reversal">
    <h1>Reverse Tax Posting</h1>
    <p v-if="errorMessage" class="tax-reversal__error">{{ errorMessage }}</p>

    <dl v-if="posting" class="tax-reversal__summary">
      <dt>Posting Number</dt>
      <dd>{{ posting.postingNumber }}</dd>
      <dt>Direction</dt>
      <dd>{{ posting.direction }}</dd>
      <dt>Tax Amount</dt>
      <dd>{{ posting.taxAmount }}</dd>
      <dt>Voucher Id</dt>
      <dd>{{ posting.voucherId }}</dd>
    </dl>

    <div class="tax-reversal__form">
      <div class="tax-reversal__field">
        <label for="reversalPostingDate">Reversal Posting Date</label>
        <DatePicker id="reversalPostingDate" v-model="reversalPostingDate" dateFormat="yy-mm-dd" />
      </div>
      <div class="tax-reversal__field">
        <label for="reversalReason">Reversal Reason</label>
        <Textarea id="reversalReason" v-model="reversalReason" rows="3" />
      </div>
    </div>

    <Button label="Reverse" severity="danger" :loading="loading" @click="submit" />
  </div>
</template>

<style scoped>
.tax-reversal__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.tax-reversal__summary {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  max-width: 40rem;
  margin-bottom: 1.5rem;
}
.tax-reversal__form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  max-width: 30rem;
  margin-bottom: 1rem;
}
.tax-reversal__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}
</style>
