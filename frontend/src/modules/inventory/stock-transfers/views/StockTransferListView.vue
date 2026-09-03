<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { stockTransfersApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { StockTransferDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const transfers = ref<StockTransferDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await stockTransfersApi.search()
    transfers.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="stock-transfer-list">
    <div class="stock-transfer-list__header">
      <h1>Stock Transfers</h1>
      <Button
        v-if="auth.hasPermission('Inventory.StockTransfer.Create')"
        label="New Stock Transfer"
        icon="pi pi-plus"
        @click="router.push('/inventory/stock-transfers/new')"
      />
    </div>

    <DataTable
      :value="transfers"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/stock-transfers/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="sourceWarehouseId" header="Source Warehouse" />
      <Column field="destinationWarehouseId" header="Destination Warehouse" />
      <Column field="transferReason" header="Reason" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.stock-transfer-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
