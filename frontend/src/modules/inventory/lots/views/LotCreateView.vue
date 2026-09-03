<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { lotsApi } from '../api'
import type { CreateLotRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  productId: '',
  lotNumber: '',
  manufacturingDate: null as Date | null,
  expirationDate: null as Date | null,
  supplierLotNumber: '',
  remark: ''
})

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateLotRequest = {
      productId: form.productId,
      lotNumber: form.lotNumber,
      manufacturingDate: toIsoDate(form.manufacturingDate),
      expirationDate: toIsoDate(form.expirationDate),
      supplierLotNumber: form.supplierLotNumber || null,
      remark: form.remark || null
    }
    const id = await lotsApi.create(request)
    router.push(`/inventory/lots/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Lot. The Product must exist, and this Lot Number must not already be registered for it.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="lot-create">
    <h1>New Lot</h1>
    <p class="lot-create__hint">
      Registering a Lot's master data is independent of the Stock Ledger - it can be done before or after a
      Goods Receipt first posts stock under the same Lot Number.
    </p>

    <div class="lot-create__field">
      <label for="productId">Product Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="lot-create__field">
      <label for="lotNumber">Lot Number</label>
      <InputText id="lotNumber" v-model="form.lotNumber" />
    </div>
    <div class="lot-create__field">
      <label for="manufacturingDate">Manufacturing Date (optional)</label>
      <DatePicker id="manufacturingDate" v-model="form.manufacturingDate" showIcon />
    </div>
    <div class="lot-create__field">
      <label for="expirationDate">Expiration Date (optional)</label>
      <DatePicker id="expirationDate" v-model="form.expirationDate" showIcon />
    </div>
    <div class="lot-create__field">
      <label for="supplierLotNumber">Supplier Lot Number (optional)</label>
      <InputText id="supplierLotNumber" v-model="form.supplierLotNumber" />
    </div>
    <div class="lot-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <p v-if="errorMessage" class="lot-create__error">{{ errorMessage }}</p>

    <div class="lot-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.lot-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.lot-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.lot-create__error {
  color: var(--p-red-500, #e24c4c);
}
.lot-create__actions {
  margin-top: 1rem;
}
</style>
