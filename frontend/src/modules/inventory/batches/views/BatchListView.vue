<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { batchesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { BatchDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const batches = ref<BatchDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await batchesApi.search()
    batches.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="batch-list">
    <div class="batch-list__header">
      <h1>Batches</h1>
      <Button
        v-if="auth.hasPermission('Inventory.Batch.Create')"
        label="New Batch"
        icon="pi pi-plus"
        @click="router.push('/inventory/batches/new')"
      />
    </div>

    <DataTable
      :value="batches"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/batches/${e.data.id}`)"
    >
      <Column field="batchNumber" header="Batch Number" />
      <Column field="productId" header="Product" />
      <Column field="lotId" header="Lot" />
      <Column field="expirationDate" header="Expiration Date" />
      <Column field="supplierBatchNumber" header="Supplier Batch Number" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.batch-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
