<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { invoiceRequestsApi } from '../api'
import type { InvoiceRequestDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const invoiceRequests = ref<InvoiceRequestDto[]>([])
const loading = ref(false)
const keyword = ref('')
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Draft', value: 'Draft' },
  { label: 'Submitted', value: 'Submitted' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Rejected', value: 'Rejected' },
  { label: 'Cancelled', value: 'Cancelled' }
]

async function load() {
  loading.value = true
  try {
    const result = await invoiceRequestsApi.search(page.value, pageSize.value, keyword.value || undefined, status.value || undefined)
    invoiceRequests.value = result.items
    totalRecords.value = result.totalCount
  } finally {
    loading.value = false
  }
}

function onPage(event: { page: number; rows: number }) {
  page.value = event.page + 1
  pageSize.value = event.rows
  load()
}

function onRowClick(event: { data: InvoiceRequestDto }) {
  router.push(`/sales/invoice-requests/${event.data.id}`)
}

watch([keyword, status], () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="invoice-request-list">
    <div class="invoice-request-list__header">
      <h1>{{ t('invoiceRequest.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.InvoiceRequest.Create')"
        :label="t('invoiceRequest.newInvoiceRequest')"
        icon="pi pi-plus"
        @click="router.push('/sales/invoice-requests/new')"
      />
    </div>

    <div class="invoice-request-list__filters">
      <InputText v-model="keyword" placeholder="Search" />
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('invoiceRequest.filterByStatus')" />
    </div>

    <DataTable
      :value="invoiceRequests"
      :loading="loading"
      dataKey="id"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
      @row-click="onRowClick"
    >
      <Column field="code" :header="t('invoiceRequest.code')" />
      <Column field="requestedAmount" :header="t('invoiceRequest.requestedAmount')" />
      <Column field="status" :header="t('invoiceRequest.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.invoice-request-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.invoice-request-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
