<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { purchaseReturnsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { PurchaseReturnDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const purchaseReturns = ref<PurchaseReturnDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await purchaseReturnsApi.search()
    purchaseReturns.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="purchase-return-list">
    <div class="purchase-return-list__header">
      <h1>Purchase Returns</h1>
      <Button
        v-if="auth.hasPermission('Purchase.PurchaseReturn.Create')"
        label="New Purchase Return"
        icon="pi pi-plus"
        @click="router.push('/purchase/purchase-returns/new')"
      />
    </div>

    <DataTable
      :value="purchaseReturns"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/purchase-returns/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="goodsReceiptId" header="Goods Receipt" />
      <Column field="returnReason" header="Reason" />
      <Column field="returnDate" header="Return Date" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.purchase-return-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
