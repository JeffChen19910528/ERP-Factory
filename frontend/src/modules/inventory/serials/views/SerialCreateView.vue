<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Button from 'primevue/button'
import { serialsApi } from '../api'
import type { CreateSerialRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  productId: '',
  serialNumber: '',
  lotId: '',
  batchId: '',
  remark: ''
})

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateSerialRequest = {
      productId: form.productId,
      serialNumber: form.serialNumber,
      lotId: form.lotId || null,
      batchId: form.batchId || null,
      remark: form.remark || null
    }
    const id = await serialsApi.create(request)
    router.push(`/inventory/serials/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Serial. The Product must exist, this Serial Number must not already be registered for it, and any Lot/Batch given must exist and belong to the same Product.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="serial-create">
    <h1>New Serial</h1>
    <p class="serial-create__hint">
      Registering a Serial's master data is independent of the Stock Ledger. Linking to a Lot and/or Batch
      is optional - not every serialized Product is grouped by either.
    </p>

    <div class="serial-create__field">
      <label for="productId">Product Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="serial-create__field">
      <label for="serialNumber">Serial Number</label>
      <InputText id="serialNumber" v-model="form.serialNumber" />
    </div>
    <div class="serial-create__field">
      <label for="lotId">Lot Id (optional)</label>
      <InputText id="lotId" v-model="form.lotId" />
    </div>
    <div class="serial-create__field">
      <label for="batchId">Batch Id (optional)</label>
      <InputText id="batchId" v-model="form.batchId" />
    </div>
    <div class="serial-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <p v-if="errorMessage" class="serial-create__error">{{ errorMessage }}</p>

    <div class="serial-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.serial-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.serial-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.serial-create__error {
  color: var(--p-red-500, #e24c4c);
}
.serial-create__actions {
  margin-top: 1rem;
}
</style>
