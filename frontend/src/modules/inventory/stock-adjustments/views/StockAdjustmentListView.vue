<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { stockAdjustmentsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { StockAdjustmentDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const adjustments = ref<StockAdjustmentDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await stockAdjustmentsApi.search()
    adjustments.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="stock-adjustment-list">
    <div class="stock-adjustment-list__header">
      <h1>Stock Adjustments</h1>
      <Button
        v-if="auth.hasPermission('Inventory.StockAdjustment.Create')"
        label="New Stock Adjustment"
        icon="pi pi-plus"
        @click="router.push('/inventory/stock-adjustments/new')"
      />
    </div>

    <DataTable
      :value="adjustments"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/stock-adjustments/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="reason" header="Reason" />
      <Column field="requestedByName" header="Requested By" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.stock-adjustment-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
