<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { rfqsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { RfqDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const rfqs = ref<RfqDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await rfqsApi.search()
    rfqs.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="rfq-list">
    <div class="rfq-list__header">
      <h1>Requests For Quotation</h1>
      <Button
        v-if="auth.hasPermission('Purchase.Rfq.Create')"
        label="New RFQ"
        icon="pi pi-plus"
        @click="router.push('/purchase/rfqs/new')"
      />
    </div>

    <DataTable
      :value="rfqs"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/purchase/rfqs/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="expirationDate" header="Expiration Date" />
      <Column header="Suppliers">
        <template #body="{ data }">{{ data.suppliers.length }}</template>
      </Column>
      <Column header="Lines">
        <template #body="{ data }">{{ data.lines.length }}</template>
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
.rfq-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
