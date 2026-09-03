<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { purchaseRequestsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { PurchaseRequestDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const purchaseRequests = ref<PurchaseRequestDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await purchaseRequestsApi.search()
    purchaseRequests.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="purchase-request-list">
    <div class="purchase-request-list__header">
      <h1>Purchase Requests</h1>
      <Button
        v-if="auth.hasPermission('Purchase.PurchaseRequest.Create')"
        label="New Purchase Request"
        icon="pi pi-plus"
        @click="router.push('/purchase/purchase-requests/new')"
      />
    </div>

    <DataTable
      :value="purchaseRequests"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/purchase-requests/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="requiredDate" header="Required Date" />
      <Column field="priority" header="Priority" />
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
.purchase-request-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
