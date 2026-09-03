<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { purchaseReturnsApi } from '../api'
import type { CreatePurchaseReturnLineInput, CreatePurchaseReturnRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  goodsReceiptId: '',
  returnReason: '',
  returnDate: new Date(),
  remark: ''
})

const lines = ref<CreatePurchaseReturnLineInput[]>([{ sourceGoodsReceiptLineId: '', quantity: 1 }])

function addLine() {
  lines.value.push({ sourceGoodsReceiptLineId: '', quantity: 1 })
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
    const request: CreatePurchaseReturnRequest = {
      goodsReceiptId: form.goodsReceiptId,
      returnReason: form.returnReason,
      returnDate: toIsoDate(form.returnDate),
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await purchaseReturnsApi.create(request)
    router.push(`/purchase/purchase-returns/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Purchase Return. The Goods Receipt must be Received, and every return quantity must be within its remaining amount.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="purchase-return-create">
    <h1>New Purchase Return</h1>
    <p class="purchase-return-create__hint">
      Product, Warehouse, Lot, and Batch are copied automatically from the referenced Goods Receipt line -
      a return departs from wherever the goods actually were received.
    </p>

    <div class="purchase-return-create__field">
      <label for="goodsReceiptId">Goods Receipt Id</label>
      <InputText id="goodsReceiptId" v-model="form.goodsReceiptId" />
    </div>
    <div class="purchase-return-create__field">
      <label for="returnReason">Return Reason</label>
      <InputText id="returnReason" v-model="form.returnReason" placeholder="e.g. Damaged in transit" />
    </div>
    <div class="purchase-return-create__field">
      <label for="returnDate">Return Date</label>
      <DatePicker id="returnDate" v-model="form.returnDate" />
    </div>
    <div class="purchase-return-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="purchase-return-create__line">
      <InputText v-model="line.sourceGoodsReceiptLineId" placeholder="Goods Receipt Line Id" />
      <InputNumber v-model="line.quantity" placeholder="Return Qty" />
      <InputText v-model="line.remark" placeholder="Remark (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="purchase-return-create__error">{{ errorMessage }}</p>

    <div class="purchase-return-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.purchase-return-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.purchase-return-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.purchase-return-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.purchase-return-create__error {
  color: var(--p-red-500, #e24c4c);
}
.purchase-return-create__actions {
  margin-top: 1rem;
}
</style>
