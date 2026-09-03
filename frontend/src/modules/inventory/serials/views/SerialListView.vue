<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { serialsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { SerialDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const serials = ref<SerialDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await serialsApi.search()
    serials.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="serial-list">
    <div class="serial-list__header">
      <h1>Serial Numbers</h1>
      <Button
        v-if="auth.hasPermission('Inventory.Serial.Create')"
        label="New Serial"
        icon="pi pi-plus"
        @click="router.push('/inventory/serials/new')"
      />
    </div>

    <DataTable
      :value="serials"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/serials/${e.data.id}`)"
    >
      <Column field="serialNumber" header="Serial Number" />
      <Column field="productId" header="Product" />
      <Column field="lotId" header="Lot" />
      <Column field="batchId" header="Batch" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.serial-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
