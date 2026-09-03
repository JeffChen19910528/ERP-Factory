<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { shipmentsApi } from '../api'
import type { ShipmentDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const shipments = ref<ShipmentDto[]>([])
const loading = ref(false)
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Draft', value: 'Draft' },
  { label: 'Picking', value: 'Picking' },
  { label: 'Packing', value: 'Packing' },
  { label: 'Ready To Ship', value: 'ReadyToShip' },
  { label: 'Shipped', value: 'Shipped' },
  { label: 'Delivered', value: 'Delivered' },
  { label: 'Cancelled', value: 'Cancelled' }
]

async function load() {
  loading.value = true
  try {
    const result = await shipmentsApi.search(page.value, pageSize.value, status.value)
    shipments.value = result.items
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

function onRowClick(event: { data: ShipmentDto }) {
  router.push(`/sales/shipments/${event.data.id}`)
}

watch(status, () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="shipment-list">
    <div class="shipment-list__header">
      <h1>{{ t('shipment.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.Shipment.Create')"
        :label="t('shipment.newShipment')"
        icon="pi pi-plus"
        @click="router.push('/sales/shipments/new')"
      />
    </div>

    <div class="shipment-list__filters">
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('shipment.filterByStatus')" />
    </div>

    <DataTable
      :value="shipments"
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
      <Column field="code" :header="t('shipment.code')" />
      <Column field="warehouseId" :header="t('shipment.warehouse')" />
      <Column field="trackingNumber" :header="t('shipment.trackingNumber')" />
      <Column field="shipDate" :header="t('shipment.shipDate')" />
      <Column field="status" :header="t('shipment.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.shipment-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.shipment-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
