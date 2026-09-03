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
import { salesOrdersApi } from '../api'
import type { SalesOrderDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const orders = ref<SalesOrderDto[]>([])
const loading = ref(false)
const keyword = ref('')
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Draft', value: 'Draft' },
  { label: 'Pending Approval', value: 'PendingApproval' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Rejected', value: 'Rejected' },
  { label: 'Cancelled', value: 'Cancelled' },
  { label: 'Closed', value: 'Closed' }
]

async function load() {
  loading.value = true
  try {
    const result = await salesOrdersApi.search(page.value, pageSize.value, keyword.value || undefined, status.value ?? undefined)
    orders.value = result.items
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

function onRowClick(event: { data: SalesOrderDto }) {
  router.push(`/sales/orders/${event.data.id}`)
}

watch([keyword, status], () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="sales-order-list">
    <div class="sales-order-list__header">
      <h1>{{ t('salesOrder.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.Order.Create')"
        :label="t('salesOrder.newOrder')"
        icon="pi pi-plus"
        @click="router.push('/sales/orders/new')"
      />
    </div>

    <div class="sales-order-list__filters">
      <InputText v-model="keyword" :placeholder="t('salesOrder.search')" />
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('salesOrder.filterByStatus')" />
    </div>

    <DataTable
      :value="orders"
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
      <Column field="code" :header="t('salesOrder.code')" />
      <Column field="orderDate" :header="t('salesOrder.orderDate')" />
      <Column field="deliveryDate" :header="t('salesOrder.deliveryDate')" />
      <Column field="totalAmount" :header="t('salesOrder.total')" />
      <Column field="status" :header="t('salesOrder.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.sales-order-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.sales-order-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
