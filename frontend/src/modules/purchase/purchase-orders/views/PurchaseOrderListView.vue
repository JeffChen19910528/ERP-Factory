<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { purchaseOrdersApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { PurchaseOrderDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const orders = ref<PurchaseOrderDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await purchaseOrdersApi.search()
    orders.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="purchase-order-list">
    <div class="purchase-order-list__header">
      <h1>Purchase Orders</h1>
      <div class="purchase-order-list__actions" v-if="auth.hasPermission('Purchase.PurchaseOrder.Create')">
        <Button label="New from Supplier Quotation" icon="pi pi-plus" @click="router.push('/purchase/purchase-orders/new')" />
        <Button label="New Manual Purchase Order" icon="pi pi-plus" severity="secondary" @click="router.push('/purchase/purchase-orders/new-manual')" />
      </div>
    </div>

    <DataTable
      :value="orders"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/purchase-orders/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="supplierId" header="Supplier" />
      <Column field="buyerName" header="Buyer" />
      <Column field="expectedDeliveryDate" header="Expected Delivery" />
      <Column header="Source">
        <template #body="{ data }">
          <span v-if="data.sourceSupplierQuotationId">Supplier Quotation</span>
          <span v-else>Manual</span>
        </template>
      </Column>
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.purchase-order-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.purchase-order-list__actions {
  display: flex;
  gap: 0.5rem;
}
</style>
