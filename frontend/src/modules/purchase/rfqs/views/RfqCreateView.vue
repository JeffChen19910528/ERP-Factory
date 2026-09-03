<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { rfqsApi } from '../api'
import type { CreateRfqRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  expirationDate: new Date(new Date().setDate(new Date().getDate() + 14)),
  remark: ''
})

const purchaseRequestIds = ref<string[]>([''])

function addPurchaseRequestId() {
  purchaseRequestIds.value.push('')
}

function removePurchaseRequestId(index: number) {
  purchaseRequestIds.value.splice(index, 1)
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateRfqRequest = {
      purchaseRequestIds: purchaseRequestIds.value.filter((id) => id.trim().length > 0),
      expirationDate: toIsoDate(form.expirationDate),
      remark: form.remark || null
    }
    const id = await rfqsApi.create(request)
    router.push(`/purchase/rfqs/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create RFQ. Check the referenced Purchase Requests and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="rfq-create">
    <h1>New RFQ</h1>
    <p class="rfq-create__hint">
      RFQ lines are derived automatically from the selected Purchase Requests' lines - every distinct
      Product/Warehouse pair becomes one RFQ line, with quantities summed across all selected requests.
    </p>

    <h2>Source Purchase Requests (must be Approved)</h2>
    <div v-for="(_, index) in purchaseRequestIds" :key="index" class="rfq-create__line">
      <InputText v-model="purchaseRequestIds[index]" placeholder="Purchase Request Id" />
      <Button icon="pi pi-trash" severity="danger" text @click="removePurchaseRequestId(index)" />
    </div>
    <Button label="Add Purchase Request" icon="pi pi-plus" text @click="addPurchaseRequestId" />

    <div class="rfq-create__field">
      <label for="expirationDate">Expiration Date</label>
      <DatePicker id="expirationDate" v-model="form.expirationDate" />
    </div>
    <div class="rfq-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <p v-if="errorMessage" class="rfq-create__error">{{ errorMessage }}</p>

    <div class="rfq-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.rfq-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.rfq-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.rfq-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.rfq-create__error {
  color: var(--p-red-500, #e24c4c);
}
.rfq-create__actions {
  margin-top: 1rem;
}
</style>
