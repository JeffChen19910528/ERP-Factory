<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { quotationsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { QuotationDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const quotations = ref<QuotationDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await quotationsApi.search()
    quotations.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="quotation-list">
    <div class="quotation-list__header">
      <h1>Quotations</h1>
      <Button
        v-if="auth.hasPermission('Sales.Quotation.Create')"
        label="New Quotation"
        icon="pi pi-plus"
        @click="router.push('/sales/quotations/new')"
      />
    </div>

    <DataTable :value="quotations" :loading="loading" dataKey="id" @row-click="(e) => router.push(`/sales/quotations/${e.data.id}`)">
      <Column field="code" header="Code" />
      <Column field="quotationDate" header="Date" />
      <Column field="expiryDate" header="Expiry" />
      <Column field="totalAmount" header="Total" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.quotation-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
