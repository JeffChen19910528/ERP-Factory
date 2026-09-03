<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Button from 'primevue/button'
import { goodsReceiptsApi } from '../api'
import type { GoodsReceiptDto } from '../types'

const route = useRoute()
const router = useRouter()
const purchaseOrderId = route.params.purchaseOrderId as string

const receipts = ref<GoodsReceiptDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await goodsReceiptsApi.search(1, 100, purchaseOrderId)
    receipts.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="goods-receipt-history">
    <h1>Receipt History</h1>
    <p class="goods-receipt-history__hint">
      Every Goods Receipt raised against Purchase Order
      <router-link :to="`/purchase/purchase-orders/${purchaseOrderId}`">{{ purchaseOrderId }}</router-link>
      (Multiple Receipts) - each one may cover only part of a line's ordered quantity (Partial Receipt).
    </p>

    <DataTable
      :value="receipts"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/goods-receipts/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="receiverName" header="Receiver" />
      <Column field="receiptDate" header="Receipt Date" />
      <Column field="inspectionStatus" header="Inspection" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>

    <Button
      label="Receive Remaining Quantity"
      icon="pi pi-plus"
      class="goods-receipt-history__action"
      @click="router.push(`/purchase/purchase-orders/${purchaseOrderId}/receive`)"
    />
  </div>
</template>

<style scoped>
.goods-receipt-history__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.goods-receipt-history__action {
  margin-top: 1rem;
}
</style>
