<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { goodsReceiptsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { GoodsReceiptDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const receipts = ref<GoodsReceiptDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await goodsReceiptsApi.search()
    receipts.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="goods-receipt-list">
    <div class="goods-receipt-list__header">
      <h1>Goods Receipts</h1>
      <Button
        v-if="auth.hasPermission('Purchase.GoodsReceipt.Create')"
        label="New Goods Receipt"
        icon="pi pi-plus"
        @click="router.push('/purchase/goods-receipts/new')"
      />
    </div>

    <DataTable
      :value="receipts"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/goods-receipts/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="purchaseOrderId" header="Purchase Order" />
      <Column field="receiverName" header="Receiver" />
      <Column field="receiptDate" header="Receipt Date" />
      <Column field="inspectionStatus" header="Inspection" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.goods-receipt-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
