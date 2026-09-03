<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { depreciationRunsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { DEPRECIATION_RUN_STATUSES, type DepreciationRunDto, type DepreciationRunStatus } from '../types'

const router = useRouter()
const auth = useAuthStore()

const runs = ref<DepreciationRunDto[]>([])
const loading = ref(false)

const filterStatus = ref<DepreciationRunStatus | null>(null)
const filterFiscalPeriodId = ref<string | null>(null)

async function load() {
  loading.value = true
  try {
    const result = await depreciationRunsApi.search(1, 100, {
      status: filterStatus.value,
      fiscalPeriodId: filterFiscalPeriodId.value
    })
    runs.value = result.items
  } finally {
    loading.value = false
  }
}

function openDetail(run: DepreciationRunDto) {
  router.push({ name: 'finance-depreciation-run-detail', params: { id: run.id } })
}

function openPreview() {
  router.push({ name: 'finance-depreciation-run-preview' })
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'PendingApproval':
      return 'info'
    case 'Draft':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Reversed':
      return 'secondary'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="depreciation-run-list">
    <div class="depreciation-run-list__header">
      <h1>Depreciation Runs</h1>
      <Button
        v-if="auth.hasPermission('Finance.DepreciationRun.Preview')"
        label="Preview / New Run"
        icon="pi pi-plus"
        @click="openPreview"
      />
    </div>

    <p class="depreciation-run-list__hint">
      A Depreciation Run is always previewed first (a dry run with zero side effects), then persisted as Draft,
      then Submitted for approval - approval Posts every Eligible Line's Voucher in one go.
    </p>

    <div class="depreciation-run-list__filters">
      <Select v-model="filterStatus" :options="DEPRECIATION_RUN_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <InputText v-model="filterFiscalPeriodId" placeholder="Fiscal Period Id" @change="load" />
    </div>

    <DataTable :value="runs" :loading="loading" dataKey="id">
      <Column field="runNumber" header="Run Number" />
      <Column field="runDate" header="Run Date" />
      <Column field="scopeType" header="Scope" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Lines">
        <template #body="{ data }">{{ data.lines.length }}</template>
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
.depreciation-run-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.depreciation-run-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.depreciation-run-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
