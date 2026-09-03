<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import { useAuthStore } from '../../../../../stores/auth'
import { reportSchedulesApi } from '../api'
import type { ReportScheduleDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const schedules = ref<ReportScheduleDto[]>([])
const loading = ref(false)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

async function load() {
  loading.value = true
  try {
    const result = await reportSchedulesApi.search(page.value, pageSize.value)
    schedules.value = result.items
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

async function remove(id: string) {
  await reportSchedulesApi.remove(id)
  await load()
}

onMounted(load)
</script>

<template>
  <div class="report-schedule-list">
    <div class="report-schedule-list__header">
      <h1>Report Schedules</h1>
      <Button
        v-if="auth.hasPermission('Reporting.Schedule.Create')"
        label="New Schedule"
        icon="pi pi-plus"
        @click="router.push('/core/reporting/schedules/new')"
      />
    </div>

    <DataTable
      :value="schedules"
      :loading="loading"
      dataKey="id"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
    >
      <Column field="name" header="Name" />
      <Column field="cronExpression" header="CRON" />
      <Column field="outputFormat" header="Format" />
      <Column field="recipientEmail" header="Recipient" />
      <Column field="status" header="Status" />
      <Column header="Actions">
        <template #body="{ data }">
          <Button
            v-if="auth.hasPermission('Reporting.Schedule.Delete')"
            label="Delete"
            severity="danger"
            text
            @click="remove(data.id)"
          />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.report-schedule-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
