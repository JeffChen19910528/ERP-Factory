<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { goodsReceiptsApi } from '../api'
import type { CreateGoodsReceiptLineInput, CreateGoodsReceiptRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  purchaseOrderId: '',
  receiverId: '',
  receiverName: '',
  receiptDate: new Date(),
  remark: ''
})

const lines = ref<CreateGoodsReceiptLineInput[]>([{ sourcePurchaseOrderLineId: '', warehouseId: '', quantity: 1 }])

function addLine() {
  lines.value.push({ sourcePurchaseOrderLineId: '', warehouseId: '', quantity: 1 })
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
    const request: CreateGoodsReceiptRequest = {
      purchaseOrderId: form.purchaseOrderId,
      receiverId: form.receiverId,
      receiverName: form.receiverName,
      receiptDate: toIsoDate(form.receiptDate),
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await goodsReceiptsApi.create(request)
    router.push(`/purchase/goods-receipts/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Goods Receipt. The Purchase Order must be Approved, and every received quantity must be within its remaining amount.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="goods-receipt-create">
    <h1>New Goods Receipt</h1>
    <p class="goods-receipt-create__hint">
      Prefer a specific Purchase Order? Use
      <router-link :to="form.purchaseOrderId ? `/purchase/purchase-orders/${form.purchaseOrderId}/receive` : '/purchase/purchase-orders'">Partial Receipt</router-link>
      to see remaining quantities per line before receiving.
    </p>

    <div class="goods-receipt-create__field">
      <label for="purchaseOrderId">Purchase Order Id</label>
      <InputText id="purchaseOrderId" v-model="form.purchaseOrderId" />
    </div>
    <div class="goods-receipt-create__field">
      <label for="receiverId">Receiver Id</label>
      <InputText id="receiverId" v-model="form.receiverId" />
    </div>
    <div class="goods-receipt-create__field">
      <label for="receiverName">Receiver Name</label>
      <InputText id="receiverName" v-model="form.receiverName" />
    </div>
    <div class="goods-receipt-create__field">
      <label for="receiptDate">Receipt Date</label>
      <DatePicker id="receiptDate" v-model="form.receiptDate" />
    </div>
    <div class="goods-receipt-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="goods-receipt-create__line">
      <InputText v-model="line.sourcePurchaseOrderLineId" placeholder="Purchase Order Line Id" />
      <InputText v-model="line.warehouseId" placeholder="Warehouse Id" />
      <InputNumber v-model="line.quantity" placeholder="Qty" />
      <InputText v-model="line.lotNumber" placeholder="Lot (optional)" />
      <InputText v-model="line.batchNumber" placeholder="Batch (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="goods-receipt-create__error">{{ errorMessage }}</p>

    <div class="goods-receipt-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.goods-receipt-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.goods-receipt-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.goods-receipt-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.goods-receipt-create__error {
  color: var(--p-red-500, #e24c4c);
}
.goods-receipt-create__actions {
  margin-top: 1rem;
}
</style>
