<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import { periodClosingsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import { useAuthStore } from '../../../../stores/auth'
import { closingStatusSeverity, checklistResultSeverity } from '../status'
import type { PeriodClosingDto } from '../types'

/**
 * PeriodClosing's own Detail view - the frozen Checklist snapshot, Status, Reason, a Submit action (Draft
 * only, with per-Failed-item override entry), the embedded generic Workflow Approve/Reject widget
 * (PendingApproval only - Workflow's own generic endpoints, no Finance-side approve/reject exists), and
 * once Executed the outcome is visible on the targeted FiscalPeriod's own Status (see the Fiscal Year
 * detail page - this row never duplicates that Status).
 */

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const closing = ref<PeriodClosingDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showRejectDialog = ref(false)
const rejectReason = ref('')

/** Keyed by ClosingChecklistItem.Id - only Failed items in a Draft closing are ever editable. */
const overrides = reactive<Record<string, string>>({})

const isDraft = computed(() => closing.value?.status === 'Draft')
const isReopen = computed(() => closing.value?.closingType === 'PeriodReopen')

// Reopen is the more sensitive action and is gated server-side by a distinct permission
// (Finance.PeriodClosing.SubmitReopen) - mirroring FiscalPeriod.Reopen's own stricter permission relative
// to Close/Lock (security review fix, 2026-08-28). The button itself is only a convenience: the server
// independently rejects a Submit through the wrong endpoint (CLOSING_TYPE_ENDPOINT_MISMATCH) regardless.
const canSubmit = computed(
  () => isDraft.value && auth.hasPermission(isReopen.value ? 'Finance.PeriodClosing.SubmitReopen' : 'Finance.PeriodClosing.Submit')
)

async function load() {
  closing.value = await periodClosingsApi.getById(id)
  Object.keys(overrides).forEach((key) => delete overrides[key])
  for (const item of closing.value.checklist) {
    if (item.overrideJustification) overrides[item.id] = item.overrideJustification
  }
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    const overrideList = Object.entries(overrides)
      .filter(([, justification]) => justification.trim().length > 0)
      .map(([checklistItemId, overrideJustification]) => ({ checklistItemId, overrideJustification }))
    if (isReopen.value) {
      await periodClosingsApi.submitReopen(id, { overrides: overrideList })
    } else {
      await periodClosingsApi.submitClose(id, { overrides: overrideList })
    }
    await load()
  } catch {
    errorMessage.value =
      'Failed to submit. Every Checklist item must be Passed/NotApplicable, or Failed with a non-empty Override Justification (PERIOD_CLOSING_UNRESOLVED_EXCEPTIONS).'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!closing.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(closing.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!closing.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(closing.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="closing" class="period-closing-detail">
    <div class="period-closing-detail__header">
      <h1>Period Closing - {{ closing.closingType }}</h1>
      <Tag :value="closing.status" :severity="closingStatusSeverity(closing.status)" />
      <Tag v-if="closing.hasExceptions" value="Has Exceptions" severity="warn" />
    </div>

    <p class="period-closing-detail__notice">
      <i class="pi pi-shield" /> This Checklist is a point-in-time decision aid frozen at Submit time - it is
      never re-run at Execute. The real-time enforcement remains each posting command's own
      FiscalPeriodResolution.RequireOpenAsync check, unaffected by anything shown here.
    </p>

    <p v-if="errorMessage" class="period-closing-detail__error">{{ errorMessage }}</p>

    <dl class="period-closing-detail__meta">
      <dt>Fiscal Period Id</dt>
      <dd>{{ closing.fiscalPeriodId }}</dd>
      <dt>Fiscal Year Id</dt>
      <dd>{{ closing.fiscalYearId }}</dd>
      <dt>Reason</dt>
      <dd>{{ closing.reason }}</dd>
      <dt>Created</dt>
      <dd>{{ closing.createdAt }} by {{ closing.createdBy }}</dd>
      <template v-if="closing.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ closing.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="period-closing-detail__actions">
      <Button v-if="canSubmit" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="closing.status === 'PendingApproval' && closing.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
    </div>

    <p v-if="closing.status === 'Executed'" class="period-closing-detail__executed">
      Executed - the targeted Fiscal Period's own Status has been updated accordingly. See the
      <router-link :to="{ name: 'finance-fiscal-year-detail', params: { id: closing.fiscalYearId } }">
        Fiscal Year detail page
      </router-link>
      for the current outcome.
    </p>

    <h2>Checklist</h2>
    <DataTable :value="closing.checklist" dataKey="id">
      <Column field="itemType" header="Item" />
      <Column header="Result">
        <template #body="{ data }">
          <Tag :value="data.result" :severity="checklistResultSeverity(data.result)" />
        </template>
      </Column>
      <Column field="detail" header="Detail" />
      <Column header="Override Justification">
        <template #body="{ data }">
          <InputText
            v-if="isDraft && data.result === 'Failed'"
            v-model="overrides[data.id]"
            placeholder="Required to Submit with this item Failed"
            style="width: 100%"
          />
          <span v-else>{{ data.overrideJustification ?? '-' }}</span>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showRejectDialog" header="Reject Period Closing" modal :style="{ width: '26rem' }">
      <InputText v-model="rejectReason" placeholder="Reason" style="width: 100%" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.period-closing-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.period-closing-detail__notice {
  background: var(--p-yellow-50, #fffbeb);
  border: 1px solid var(--p-yellow-200, #fde68a);
  border-radius: 0.375rem;
  padding: 0.5rem 0.75rem;
  color: var(--p-yellow-800, #92400e);
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 1rem 0;
  max-width: 56rem;
}
.period-closing-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.period-closing-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.period-closing-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.period-closing-detail__executed {
  color: var(--p-green-700, #15803d);
  margin: 1rem 0;
}
</style>
