<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { lotsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { LotDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const lots = ref<LotDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await lotsApi.search()
    lots.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="lot-list">
    <div class="lot-list__header">
      <h1>Lots</h1>
      <Button
        v-if="auth.hasPermission('Inventory.Lot.Create')"
        label="New Lot"
        icon="pi pi-plus"
        @click="router.push('/inventory/lots/new')"
      />
    </div>

    <DataTable
      :value="lots"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/lots/${e.data.id}`)"
    >
      <Column field="lotNumber" header="Lot Number" />
      <Column field="productId" header="Product" />
      <Column field="expirationDate" header="Expiration Date" />
      <Column field="supplierLotNumber" header="Supplier Lot Number" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.lot-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
