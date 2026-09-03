<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { depreciationRunsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { DepreciationRunDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const run = ref<DepreciationRunDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

async function load() {
  run.value = await depreciationRunsApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await depreciationRunsApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to Submit Depreciation Run. It must be Draft.'
  } finally {
    busy.value = false
  }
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

function outcomeSeverity(outcome: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Posted':
      return 'success'
    case 'Eligible':
      return 'info'
    case 'Skipped':
      return 'warn'
    case 'Failed':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="run" class="depreciation-run-detail">
    <div class="depreciation-run-detail__header">
      <h1>{{ run.runNumber }}</h1>
      <Tag :value="run.status" :severity="statusSeverity(run.status)" />
    </div>

    <p v-if="errorMessage" class="depreciation-run-detail__error">{{ errorMessage }}</p>

    <dl class="depreciation-run-detail__meta">
      <dt>Fiscal Period</dt>
      <dd>{{ run.fiscalPeriodId }}</dd>
      <dt>Run Date</dt>
      <dd>{{ run.runDate }}</dd>
      <dt>Scope</dt>
      <dd>
        {{ run.scopeType }}
        <span v-if="run.scopeType === 'AssetCategory'"> ({{ run.scopeAssetCategoryId }})</span>
        <span v-else-if="run.scopeType === 'ExplicitAssets'"> ({{ run.scopeAssetIds.length }} Assets)</span>
      </dd>
      <dt v-if="run.rejectionReason">Rejection Reason</dt>
      <dd v-if="run.rejectionReason">{{ run.rejectionReason }}</dd>
    </dl>

    <div class="depreciation-run-detail__actions">
      <Button
        v-if="run.status === 'Draft' && !run.workflowInstanceId && auth.hasPermission('Finance.DepreciationRun.Submit')"
        label="Submit"
        severity="success"
        :loading="busy"
        @click="submit"
      />
      <span v-if="run.workflowInstanceId" class="depreciation-run-detail__pending-hint">
        An approval is pending on this Run (Workflow Instance {{ run.workflowInstanceId }}). Use the Approvals
        inbox to Approve/Reject it.
      </span>
    </div>

    <h2>Lines</h2>
    <DataTable :value="run.lines" dataKey="id">
      <Column header="Fixed Asset">
        <template #body="{ data }">
          <router-link :to="`/finance/fixed-assets/${data.fixedAssetId}`">{{ data.fixedAssetId }}</router-link>
        </template>
      </Column>
      <Column header="Depreciation Schedule">
        <template #body="{ data }">
          <router-link :to="`/finance/depreciation-schedules/${data.depreciationScheduleId}`">
            {{ data.depreciationScheduleId }}
          </router-link>
        </template>
      </Column>
      <Column field="depreciationAmount" header="Amount" />
      <Column header="Outcome">
        <template #body="{ data }">
          <Tag :value="data.outcome" :severity="outcomeSeverity(data.outcome)" />
        </template>
      </Column>
      <Column header="Reason">
        <template #body="{ data }">{{ data.skipReason ?? data.failureReason ?? '-' }}</template>
      </Column>
      <Column header="Voucher">
        <template #body="{ data }">
          <router-link v-if="data.voucherId" :to="`/finance/vouchers/${data.voucherId}`">{{ data.voucherId }}</router-link>
          <span v-else>-</span>
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.depreciation-run-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.depreciation-run-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.depreciation-run-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.depreciation-run-detail__actions {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin: 1rem 0;
}
.depreciation-run-detail__pending-hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 28rem;
}
</style>
