<script setup lang="ts">
import { onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Button from 'primevue/button'
import { reportExecutionsApi } from '../api'
import type { ReportExecutionDto } from '../types'

const executions = ref<ReportExecutionDto[]>([])
const loading = ref(false)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

async function load() {
  loading.value = true
  try {
    const result = await reportExecutionsApi.search(page.value, pageSize.value)
    executions.value = result.items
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

function statusSeverity(status: string) {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Failed':
      return 'danger'
    case 'Running':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="report-execution-list">
    <h1>Report Execution History</h1>

    <DataTable
      :value="executions"
      :loading="loading"
      dataKey="id"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
    >
      <Column field="requestedByName" header="Requested By" />
      <Column field="requestedAt" header="Requested At" />
      <Column field="outputFormat" header="Format" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Result">
        <template #body="{ data }">
          <a v-if="data.status === 'Completed'" :href="reportExecutionsApi.downloadUrl(data.id)" target="_blank" rel="noopener">
            <Button label="Download" icon="pi pi-download" text />
          </a>
          <span v-else-if="data.status === 'Failed'">{{ data.errorMessage }}</span>
        </template>
      </Column>
    </DataTable>
  </div>
</template>
