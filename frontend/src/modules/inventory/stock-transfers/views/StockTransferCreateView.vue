<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { stockTransfersApi } from '../api'
import type { CreateStockTransferLineInput, CreateStockTransferRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  sourceWarehouseId: '',
  destinationWarehouseId: '',
  transferReason: '',
  transferDate: new Date(),
  remark: ''
})

const lines = ref<CreateStockTransferLineInput[]>([
  { productId: '', lotNumber: '', batchNumber: '', sourceZoneCode: '', destinationZoneCode: '', quantity: 1, remark: '' }
])

function addLine() {
  lines.value.push({ productId: '', lotNumber: '', batchNumber: '', sourceZoneCode: '', destinationZoneCode: '', quantity: 1, remark: '' })
}

function removeLine(index: number) {
  lines.value.splice(index, 1)
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateStockTransferRequest = {
      sourceWarehouseId: form.sourceWarehouseId,
      destinationWarehouseId: form.destinationWarehouseId,
      transferReason: form.transferReason,
      transferDate: toIsoDate(form.transferDate),
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await stockTransfersApi.create(request)
    router.push(`/inventory/stock-transfers/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Stock Transfer. Source and Destination Warehouse must both exist, be Active, and differ from each other, and every Product must exist.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="stock-transfer-create">
    <h1>New Stock Transfer</h1>
    <p class="stock-transfer-create__hint">
      Stock is never changed directly here - a Goods Issue at the Source Warehouse and a Goods Receipt at
      the Destination Warehouse are only posted through the Inventory Posting Service once this request is
      Approved and Completed.
    </p>

    <div class="stock-transfer-create__field">
      <label for="sourceWarehouseId">Source Warehouse Id</label>
      <InputText id="sourceWarehouseId" v-model="form.sourceWarehouseId" />
    </div>
    <div class="stock-transfer-create__field">
      <label for="destinationWarehouseId">Destination Warehouse Id</label>
      <InputText id="destinationWarehouseId" v-model="form.destinationWarehouseId" />
    </div>
    <div class="stock-transfer-create__field">
      <label for="transferReason">Transfer Reason</label>
      <InputText id="transferReason" v-model="form.transferReason" placeholder="e.g. Rebalancing stock" />
    </div>
    <div class="stock-transfer-create__field">
      <label for="transferDate">Transfer Date</label>
      <DatePicker id="transferDate" v-model="form.transferDate" />
    </div>
    <div class="stock-transfer-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="stock-transfer-create__line">
      <InputText v-model="line.productId" placeholder="Product Id" />
      <InputText v-model="line.lotNumber" placeholder="Lot (optional)" />
      <InputText v-model="line.batchNumber" placeholder="Batch (optional)" />
      <InputText v-model="line.sourceZoneCode" placeholder="Source Zone (optional)" />
      <InputText v-model="line.destinationZoneCode" placeholder="Destination Zone (optional)" />
      <InputNumber v-model="line.quantity" placeholder="Quantity" />
      <InputText v-model="line.remark" placeholder="Remark (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="stock-transfer-create__error">{{ errorMessage }}</p>

    <div class="stock-transfer-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.stock-transfer-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.stock-transfer-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.stock-transfer-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
  flex-wrap: wrap;
}
.stock-transfer-create__error {
  color: var(--p-red-500, #e24c4c);
}
.stock-transfer-create__actions {
  margin-top: 1rem;
}
</style>
