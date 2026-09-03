<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { goodsReceiptsApi } from '../api'
import type { CreateGoodsReceiptLineInput, RemainingPurchaseOrderLineDto } from '../types'

const route = useRoute()
const router = useRouter()
const purchaseOrderId = route.params.purchaseOrderId as string

const remainingLines = ref<RemainingPurchaseOrderLineDto[]>([])
const loading = ref(false)
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  receiverId: '',
  receiverName: '',
  receiptDate: new Date(),
  remark: ''
})

/** One editable row per remaining Purchase Order line - warehouseId/quantity default to the full
 * remaining amount but the Receiver can lower Quantity for a genuine Partial Receipt, or set it to 0 to
 * skip a line entirely this time. */
const lineInputs = ref<Record<string, { warehouseId: string; quantity: number; lotNumber: string; batchNumber: string }>>({})

async function load() {
  loading.value = true
  try {
    remainingLines.value = await goodsReceiptsApi.getRemainingLines(purchaseOrderId)
    for (const line of remainingLines.value) {
      lineInputs.value[line.purchaseOrderLineId] = {
        warehouseId: '',
        quantity: line.remainingQuantity,
        lotNumber: '',
        batchNumber: ''
      }
    }
  } finally {
    loading.value = false
  }
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const lines: CreateGoodsReceiptLineInput[] = remainingLines.value
      .filter((line) => lineInputs.value[line.purchaseOrderLineId].quantity > 0)
      .map((line) => {
        const input = lineInputs.value[line.purchaseOrderLineId]
        return {
          sourcePurchaseOrderLineId: line.purchaseOrderLineId,
          warehouseId: input.warehouseId,
          quantity: input.quantity,
          lotNumber: input.lotNumber || null,
          batchNumber: input.batchNumber || null
        }
      })

    const id = await goodsReceiptsApi.create({
      purchaseOrderId,
      receiverId: form.receiverId,
      receiverName: form.receiverName,
      receiptDate: toIsoDate(form.receiptDate),
      remark: form.remark || null,
      lines
    })
    router.push(`/purchase/goods-receipts/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create the Goods Receipt. Check that quantities do not exceed what remains on each line.'
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="goods-receipt-partial">
    <h1>Receive Purchase Order {{ purchaseOrderId }}</h1>
    <p class="goods-receipt-partial__hint">
      Each line shows what remains outstanding. Lower Quantity to receive only part of a line (Partial
      Receipt) - the remainder stays available for a further Goods Receipt later.
    </p>

    <div class="goods-receipt-partial__field">
      <label for="receiverId">Receiver Id</label>
      <InputText id="receiverId" v-model="form.receiverId" />
    </div>
    <div class="goods-receipt-partial__field">
      <label for="receiverName">Receiver Name</label>
      <InputText id="receiverName" v-model="form.receiverName" />
    </div>
    <div class="goods-receipt-partial__field">
      <label for="receiptDate">Receipt Date</label>
      <DatePicker id="receiptDate" v-model="form.receiptDate" />
    </div>
    <div class="goods-receipt-partial__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Remaining Lines</h2>
    <DataTable :value="remainingLines" :loading="loading" dataKey="purchaseOrderLineId">
      <Column field="productId" header="Product" />
      <Column field="orderedQuantity" header="Ordered" />
      <Column field="receivedQuantity" header="Already Received" />
      <Column field="remainingQuantity" header="Remaining" />
      <Column header="Receive Qty">
        <template #body="{ data }">
          <InputNumber v-model="lineInputs[data.purchaseOrderLineId].quantity" :max="data.remainingQuantity" :min="0" />
        </template>
      </Column>
      <Column header="Warehouse">
        <template #body="{ data }">
          <InputText v-model="lineInputs[data.purchaseOrderLineId].warehouseId" placeholder="Warehouse Id" />
        </template>
      </Column>
      <Column header="Lot">
        <template #body="{ data }">
          <InputText v-model="lineInputs[data.purchaseOrderLineId].lotNumber" placeholder="Optional" />
        </template>
      </Column>
      <Column header="Batch">
        <template #body="{ data }">
          <InputText v-model="lineInputs[data.purchaseOrderLineId].batchNumber" placeholder="Optional" />
        </template>
      </Column>
    </DataTable>

    <p v-if="errorMessage" class="goods-receipt-partial__error">{{ errorMessage }}</p>

    <div class="goods-receipt-partial__actions">
      <Button label="Create Goods Receipt" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.goods-receipt-partial__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.goods-receipt-partial__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.goods-receipt-partial__error {
  color: var(--p-red-500, #e24c4c);
}
.goods-receipt-partial__actions {
  margin-top: 1rem;
}
</style>
