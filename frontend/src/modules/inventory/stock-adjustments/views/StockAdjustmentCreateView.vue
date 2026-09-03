<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Dropdown from 'primevue/dropdown'
import Button from 'primevue/button'
import { stockAdjustmentsApi } from '../api'
import type { CreateStockAdjustmentLineInput, CreateStockAdjustmentRequest, StockAdjustmentDirectionInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)
const directionOptions: StockAdjustmentDirectionInput[] = ['Positive', 'Negative']

const form = reactive({
  reason: '',
  referenceDocumentType: '',
  referenceDocumentId: '',
  remark: ''
})

const lines = ref<CreateStockAdjustmentLineInput[]>([
  { productId: '', warehouseId: '', lotNumber: '', batchNumber: '', direction: 'Positive', quantity: 1, remark: '' }
])

function addLine() {
  lines.value.push({ productId: '', warehouseId: '', lotNumber: '', batchNumber: '', direction: 'Positive', quantity: 1, remark: '' })
}

function removeLine(index: number) {
  lines.value.splice(index, 1)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateStockAdjustmentRequest = {
      reason: form.reason,
      referenceDocumentType: form.referenceDocumentType || null,
      referenceDocumentId: form.referenceDocumentId || null,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await stockAdjustmentsApi.create(request)
    router.push(`/inventory/stock-adjustments/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Stock Adjustment. The Warehouse and every Product must exist, and each line quantity must be greater than zero.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="stock-adjustment-create">
    <h1>New Stock Adjustment</h1>
    <p class="stock-adjustment-create__hint">
      Stock is never changed directly here - an Inventory Adjustment is only posted through the Inventory
      Posting Service once this request is Approved and Completed.
    </p>

    <div class="stock-adjustment-create__field">
      <label for="reason">Reason</label>
      <InputText id="reason" v-model="form.reason" placeholder="e.g. Damaged in warehouse" />
    </div>
    <div class="stock-adjustment-create__field">
      <label for="referenceDocumentType">Reference Document Type (optional)</label>
      <InputText id="referenceDocumentType" v-model="form.referenceDocumentType" placeholder="e.g. Inventory.CycleCountPlan" />
    </div>
    <div class="stock-adjustment-create__field">
      <label for="referenceDocumentId">Reference Document Id (optional)</label>
      <InputText id="referenceDocumentId" v-model="form.referenceDocumentId" />
    </div>
    <div class="stock-adjustment-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="stock-adjustment-create__line">
      <InputText v-model="line.productId" placeholder="Product Id" />
      <InputText v-model="line.warehouseId" placeholder="Warehouse Id" />
      <InputText v-model="line.lotNumber" placeholder="Lot (optional)" />
      <InputText v-model="line.batchNumber" placeholder="Batch (optional)" />
      <Dropdown v-model="line.direction" :options="directionOptions" placeholder="Direction" />
      <InputNumber v-model="line.quantity" placeholder="Quantity" />
      <InputText v-model="line.remark" placeholder="Remark (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="stock-adjustment-create__error">{{ errorMessage }}</p>

    <div class="stock-adjustment-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.stock-adjustment-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.stock-adjustment-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.stock-adjustment-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
  flex-wrap: wrap;
}
.stock-adjustment-create__error {
  color: var(--p-red-500, #e24c4c);
}
.stock-adjustment-create__actions {
  margin-top: 1rem;
}
</style>
