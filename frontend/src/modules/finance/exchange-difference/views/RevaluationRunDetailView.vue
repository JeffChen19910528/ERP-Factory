<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { revaluationRunsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { RevaluationRunDto } from '../types'

/**
 * Revaluation Run Detail - header, every RevaluationResult row with its rates/amounts/outcome, Submit
 * (Draft -> PendingApproval), link to the posted Voucher, link to Reverse
 * (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Lifecycle #3/#4/#5). Approve/Reject
 * are deliberately absent here - Workflow's own generic endpoints are the only path.
 */

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const run = ref<RevaluationRunDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

async function load() {
  run.value = await revaluationRunsApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await revaluationRunsApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to Submit Revaluation Run. It must be Draft.'
  } finally {
    busy.value = false
  }
}

function openReverse() {
  router.push({ name: 'finance-revaluation-run-reverse', params: { id } })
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

function differenceSeverity(outcome: string): 'success' | 'danger' | 'secondary' {
  switch (outcome) {
    case 'Gain':
      return 'success'
    case 'Loss':
      return 'danger'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="run" class="revaluation-run-detail">
    <div class="revaluation-run-detail__header">
      <h1>{{ run.runNumber }}</h1>
      <Tag :value="run.status" :severity="statusSeverity(run.status)" />
    </div>

    <p v-if="errorMessage" class="revaluation-run-detail__error">{{ errorMessage }}</p>

    <dl class="revaluation-run-detail__meta">
      <dt>Difference Type</dt>
      <dd>{{ run.differenceType }}</dd>
      <dt>Fiscal Period</dt>
      <dd>{{ run.fiscalPeriodId }}</dd>
      <dt>Revaluation Date</dt>
      <dd>{{ run.revaluationDate }}</dd>
      <dt>Scope</dt>
      <dd>
        {{ run.scopeType }}
        <span v-if="run.scopeType === 'Currency'"> ({{ run.scopeCurrencyId }})</span>
        <span v-else-if="run.scopeType === 'ExplicitAccounts'"> ({{ run.scopeAccountIds.length }} Accounts)</span>
      </dd>
      <dt>Exchange Gain Account</dt>
      <dd>{{ run.exchangeGainAccountId }}</dd>
      <dt>Exchange Loss Account</dt>
      <dd>{{ run.exchangeLossAccountId }}</dd>
      <dt>Total Exchange Gain</dt>
      <dd>{{ run.totalExchangeGain }}</dd>
      <dt>Total Exchange Loss</dt>
      <dd>{{ run.totalExchangeLoss }}</dd>
      <dt v-if="run.voucherId">Voucher</dt>
      <dd v-if="run.voucherId">
        <router-link :to="`/finance/vouchers/${run.voucherId}`">{{ run.voucherId }}</router-link>
      </dd>
      <dt v-if="run.reversalVoucherId">Reversal Voucher</dt>
      <dd v-if="run.reversalVoucherId">
        <router-link :to="`/finance/vouchers/${run.reversalVoucherId}`">{{ run.reversalVoucherId }}</router-link>
      </dd>
      <dt v-if="run.reversalReason">Reversal Reason</dt>
      <dd v-if="run.reversalReason">{{ run.reversalReason }}</dd>
      <dt v-if="run.rejectionReason">Rejection Reason</dt>
      <dd v-if="run.rejectionReason">{{ run.rejectionReason }}</dd>
    </dl>

    <div class="revaluation-run-detail__actions">
      <Button
        v-if="run.status === 'Draft' && !run.workflowInstanceId && auth.hasPermission('Finance.RevaluationRun.Submit')"
        label="Submit"
        severity="success"
        :loading="busy"
        @click="submit"
      />
      <Button
        v-if="run.status === 'Posted' && auth.hasPermission('Finance.RevaluationRun.Reverse')"
        label="Reverse"
        severity="danger"
        outlined
        @click="openReverse"
      />
      <span v-if="run.workflowInstanceId && run.status === 'PendingApproval'" class="revaluation-run-detail__pending-hint">
        An approval is pending on this Run (Workflow Instance {{ run.workflowInstanceId }}). Use the Approvals
        inbox to Approve/Reject it.
      </span>
    </div>

    <h2>Results</h2>
    <DataTable :value="run.results" dataKey="id">
      <Column field="accountId" header="Account" />
      <Column field="currencyId" header="Currency" />
      <Column field="accountGroup" header="Group" />
      <Column field="foreignCurrencyAmount" header="FC Amount" />
      <Column field="previousRate" header="Previous Rate" />
      <Column field="revaluationRate" header="Revaluation Rate" />
      <Column field="carryingFunctionalAmount" header="Carrying" />
      <Column field="revaluedFunctionalAmount" header="Revalued" />
      <Column field="exchangeDifferenceAmount" header="Difference" />
      <Column header="Gain / Loss">
        <template #body="{ data }">
          <Tag :value="data.differenceOutcome" :severity="differenceSeverity(data.differenceOutcome)" />
        </template>
      </Column>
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
.revaluation-run-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.revaluation-run-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.revaluation-run-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.revaluation-run-detail__actions {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.revaluation-run-detail__pending-hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 28rem;
}
</style>
