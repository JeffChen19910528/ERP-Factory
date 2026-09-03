<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { batchesApi } from '../api'
import type { CreateBatchRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  productId: '',
  batchNumber: '',
  lotId: '',
  manufacturingDate: null as Date | null,
  expirationDate: null as Date | null,
  supplierBatchNumber: '',
  remark: ''
})

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateBatchRequest = {
      productId: form.productId,
      batchNumber: form.batchNumber,
      lotId: form.lotId || null,
      manufacturingDate: toIsoDate(form.manufacturingDate),
      expirationDate: toIsoDate(form.expirationDate),
      supplierBatchNumber: form.supplierBatchNumber || null,
      remark: form.remark || null
    }
    const id = await batchesApi.create(request)
    router.push(`/inventory/batches/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Batch. The Product must exist, this Batch Number must not already be registered for it, and if a Lot is given it must exist and belong to the same Product.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="batch-create">
    <h1>New Batch</h1>
    <p class="batch-create__hint">
      Registering a Batch's master data is independent of the Stock Ledger - it can be done before or after
      a Goods Receipt first posts stock under the same Batch Number. Linking to a Lot is optional.
    </p>

    <div class="batch-create__field">
      <label for="productId">Product Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="batch-create__field">
      <label for="batchNumber">Batch Number</label>
      <InputText id="batchNumber" v-model="form.batchNumber" />
    </div>
    <div class="batch-create__field">
      <label for="lotId">Lot Id (optional)</label>
      <InputText id="lotId" v-model="form.lotId" />
    </div>
    <div class="batch-create__field">
      <label for="manufacturingDate">Manufacturing Date (optional)</label>
      <DatePicker id="manufacturingDate" v-model="form.manufacturingDate" showIcon />
    </div>
    <div class="batch-create__field">
      <label for="expirationDate">Expiration Date (optional)</label>
      <DatePicker id="expirationDate" v-model="form.expirationDate" showIcon />
    </div>
    <div class="batch-create__field">
      <label for="supplierBatchNumber">Supplier Batch Number (optional)</label>
      <InputText id="supplierBatchNumber" v-model="form.supplierBatchNumber" />
    </div>
    <div class="batch-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <p v-if="errorMessage" class="batch-create__error">{{ errorMessage }}</p>

    <div class="batch-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.batch-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.batch-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.batch-create__error {
  color: var(--p-red-500, #e24c4c);
}
.batch-create__actions {
  margin-top: 1rem;
}
</style>
