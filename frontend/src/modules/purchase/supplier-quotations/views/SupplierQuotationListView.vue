<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { supplierQuotationsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { SupplierQuotationDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const quotations = ref<SupplierQuotationDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await supplierQuotationsApi.search()
    quotations.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="supplier-quotation-list">
    <div class="supplier-quotation-list__header">
      <h1>Supplier Quotations</h1>
      <Button
        v-if="auth.hasPermission('Purchase.SupplierQuotation.Create')"
        label="New Supplier Quotation"
        icon="pi pi-plus"
        @click="router.push('/purchase/supplier-quotations/new')"
      />
    </div>

    <DataTable
      :value="quotations"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/supplier-quotations/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="rfqId" header="RFQ" />
      <Column field="supplierId" header="Supplier" />
      <Column field="validUntil" header="Valid Until" />
      <Column field="deliveryLeadTimeDays" header="Lead Time (days)" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.supplier-quotation-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
