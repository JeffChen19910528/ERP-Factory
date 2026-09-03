<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { t } from '../../../../i18n/en'
import { reservationsApi } from '../api'
import type { InventoryReservationDto } from '../types'

const router = useRouter()
const reservations = ref<InventoryReservationDto[]>([])
const loading = ref(false)
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Requested', value: 'Requested' },
  { label: 'Partially Reserved', value: 'PartiallyReserved' },
  { label: 'Reserved', value: 'Reserved' },
  { label: 'Released', value: 'Released' },
  { label: 'Cancelled', value: 'Cancelled' },
  { label: 'Expired', value: 'Expired' }
]

async function load() {
  loading.value = true
  try {
    const result = await reservationsApi.search(page.value, pageSize.value, status.value)
    reservations.value = result.items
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

function onRowClick(event: { data: InventoryReservationDto }) {
  router.push(`/inventory/reservations/${event.data.id}`)
}

watch(status, () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="reservation-list">
    <div class="reservation-list__header">
      <h1>{{ t('reservation.listTitle') }}</h1>
    </div>

    <div class="reservation-list__filters">
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('reservation.filterByStatus')" />
    </div>

    <DataTable
      :value="reservations"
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
      <Column field="sourceModule" :header="t('reservation.sourceModule')" />
      <Column field="sourceEntityId" :header="t('reservation.sourceEntity')" />
      <Column field="warehouseId" :header="t('reservation.warehouse')" />
      <Column field="priority" :header="t('reservation.priority')" />
      <Column field="status" :header="t('reservation.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.reservation-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.reservation-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
