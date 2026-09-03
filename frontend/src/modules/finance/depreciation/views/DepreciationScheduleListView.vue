<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { depreciationSchedulesApi } from '../api'
import { DEPRECIATION_SCHEDULE_STATUSES, type DepreciationScheduleDto, type DepreciationScheduleStatus } from '../types'

const router = useRouter()

const schedules = ref<DepreciationScheduleDto[]>([])
const loading = ref(false)

const filterFixedAssetId = ref<string | null>(null)
const filterAssetCategoryId = ref<string | null>(null)
const filterStatus = ref<DepreciationScheduleStatus | null>(null)

async function load() {
  loading.value = true
  try {
    const result = await depreciationSchedulesApi.search(1, 100, {
      fixedAssetId: filterFixedAssetId.value,
      assetCategoryId: filterAssetCategoryId.value,
      status: filterStatus.value
    })
    schedules.value = result.items
  } finally {
    loading.value = false
  }
}

function openDetail(schedule: DepreciationScheduleDto) {
  router.push({ name: 'finance-depreciation-schedule-detail', params: { id: schedule.id } })
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'FullyDepreciated':
      return 'info'
    case 'Suspended':
    case 'Superseded':
      return 'secondary'
    default:
      return 'warn'
  }
}

onMounted(load)
</script>

<template>
  <div class="depreciation-schedule-list">
    <div class="depreciation-schedule-list__header">
      <h1>Depreciation Schedules</h1>
    </div>

    <p class="depreciation-schedule-list__hint">
      A Depreciation Schedule is created from an In Service Fixed Asset's own detail page. It generates Periods
      (Scheduled -> Posted/Reversed) as a Depreciation Run posts, until Fully Depreciated or Suspended.
    </p>

    <div class="depreciation-schedule-list__filters">
      <InputText v-model="filterFixedAssetId" placeholder="Fixed Asset Id" @change="load" />
      <InputText v-model="filterAssetCategoryId" placeholder="Asset Category Id" @change="load" />
      <Select v-model="filterStatus" :options="DEPRECIATION_SCHEDULE_STATUSES" placeholder="All Statuses" showClear @change="load" />
    </div>

    <DataTable :value="schedules" :loading="loading" dataKey="id">
      <Column field="fixedAssetId" header="Fixed Asset Id" />
      <Column field="method" header="Method" />
      <Column field="depreciableBase" header="Depreciable Base" />
      <Column field="accumulatedDepreciation" header="Accumulated Depreciation" />
      <Column field="netBookValue" header="Net Book Value" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button label="View" size="small" text @click="openDetail(data)" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.depreciation-schedule-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.depreciation-schedule-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.depreciation-schedule-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
