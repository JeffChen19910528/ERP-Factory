<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { revaluationRunsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import {
  EXCHANGE_DIFFERENCE_TYPES,
  REVALUATION_RUN_STATUSES,
  type ExchangeDifferenceType,
  type RevaluationRunDto,
  type RevaluationRunStatus
} from '../types'

/**
 * Revaluation Run History - paged, filterable by status / period / difference type
 * (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Reporting Requirements #1). This
 * *is* the audit trail; nothing under this feature is ever deleted, so history is complete by construction.
 */

const router = useRouter()
const auth = useAuthStore()

const runs = ref<RevaluationRunDto[]>([])
const loading = ref(false)

const filterStatus = ref<RevaluationRunStatus | null>(null)
const filterFiscalPeriodId = ref<string | null>(null)
const filterDifferenceType = ref<ExchangeDifferenceType | null>(null)

async function load() {
  loading.value = true
  try {
    const result = await revaluationRunsApi.search(1, 100, {
      status: filterStatus.value,
      fiscalPeriodId: filterFiscalPeriodId.value,
      differenceType: filterDifferenceType.value
    })
    runs.value = result.items
  } finally {
    loading.value = false
  }
}

function openDetail(run: RevaluationRunDto) {
  router.push({ name: 'finance-revaluation-run-detail', params: { id: run.id } })
}

function openPreview() {
  router.push({ name: 'finance-revaluation-run-preview' })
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
  <div class="revaluation-run-list">
    <div class="revaluation-run-list__header">
      <h1>Revaluation Runs</h1>
      <Button
        v-if="auth.hasPermission('Finance.RevaluationRun.Preview')"
        label="Preview / New Run"
        icon="pi pi-plus"
        @click="openPreview"
      />
    </div>

    <p class="revaluation-run-list__hint">
      A Revaluation Run is always previewed first (a dry run with zero side effects), then persisted as Draft,
      then Submitted for approval - approval posts exactly one consolidated Voucher for the whole Run.
    </p>

    <div class="revaluation-run-list__filters">
      <Select v-model="filterStatus" :options="REVALUATION_RUN_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <Select
        v-model="filterDifferenceType" :options="EXCHANGE_DIFFERENCE_TYPES" placeholder="All Difference Types" showClear
        @change="load"
      />
      <InputText v-model="filterFiscalPeriodId" placeholder="Fiscal Period Id" @change="load" />
    </div>

    <DataTable :value="runs" :loading="loading" dataKey="id">
      <Column field="runNumber" header="Run Number" />
      <Column field="differenceType" header="Type" />
      <Column field="revaluationDate" header="Revaluation Date" />
      <Column field="scopeType" header="Scope" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="totalExchangeGain" header="Total Gain" />
      <Column field="totalExchangeLoss" header="Total Loss" />
      <Column header="Results">
        <template #body="{ data }">{{ data.results.length }}</template>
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
.revaluation-run-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.revaluation-run-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 60rem;
  margin-bottom: 1rem;
}
.revaluation-run-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
