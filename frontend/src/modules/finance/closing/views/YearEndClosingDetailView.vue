<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import { yearEndClosingsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import { useAuthStore } from '../../../../stores/auth'
import { closingStatusSeverity } from '../status'
import type { YearEndClosingDto } from '../types'

/**
 * YearEndClosing's own Detail view - the structural mirror of PeriodClosingDetailView, without a per-item
 * Checklist of its own (Year-End Closing's own readiness is a single derived check, not a persisted
 * collection - docs/specifications/usecases/finance/FinancialClosing.md, Domain Model). Reopening a Year
 * does not reopen its own Periods (Business Rule 7) - called out explicitly below per the spec's own
 * mitigation for this exact risk.
 */

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const closing = ref<YearEndClosingDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showRejectDialog = ref(false)
const rejectReason = ref('')

const isReopen = computed(() => closing.value?.closingType === 'YearReopen')

// Reopen is the more sensitive action and is gated server-side by a distinct permission
// (Finance.YearEndClosing.SubmitReopen) - mirroring PeriodClosingDetailView's own identical fix
// (security review fix, 2026-08-28).
const canSubmit = computed(
  () =>
    closing.value?.status === 'Draft' &&
    auth.hasPermission(isReopen.value ? 'Finance.YearEndClosing.SubmitReopen' : 'Finance.YearEndClosing.Submit')
)

async function load() {
  closing.value = await yearEndClosingsApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    if (isReopen.value) {
      await yearEndClosingsApi.submitReopen(id)
    } else {
      await yearEndClosingsApi.submitClose(id)
    }
    await load()
  } catch {
    errorMessage.value =
      'Failed to submit. Every Fiscal Period in this Year must already have reached Closed via an Executed PeriodClose attempt.'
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
  <div v-if="closing" class="year-end-closing-detail">
    <div class="year-end-closing-detail__header">
      <h1>Year-End Closing - {{ closing.closingType }}</h1>
      <Tag :value="closing.status" :severity="closingStatusSeverity(closing.status)" />
    </div>

    <p v-if="closing.closingType === 'YearReopen'" class="year-end-closing-detail__notice">
      <i class="pi pi-exclamation-triangle" /> Reopening a Fiscal Year does not reopen its own Fiscal
      Periods - every Period remains Closed, and posting into any of them still requires its own, separate
      Period Reopen attempt.
    </p>

    <p v-if="errorMessage" class="year-end-closing-detail__error">{{ errorMessage }}</p>

    <dl class="year-end-closing-detail__meta">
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

    <div class="year-end-closing-detail__actions">
      <Button v-if="canSubmit" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="closing.status === 'PendingApproval' && closing.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
    </div>

    <p v-if="closing.status === 'Executed'" class="year-end-closing-detail__executed">
      Executed - the targeted Fiscal Year's own Status has been updated accordingly. See the
      <router-link :to="{ name: 'finance-fiscal-year-detail', params: { id: closing.fiscalYearId } }">
        Fiscal Year detail page
      </router-link>
      for the current outcome.
    </p>

    <Dialog v-model:visible="showRejectDialog" header="Reject Year-End Closing" modal :style="{ width: '26rem' }">
      <InputText v-model="rejectReason" placeholder="Reason" style="width: 100%" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.year-end-closing-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.year-end-closing-detail__notice {
  background: var(--p-yellow-50, #fffbeb);
  border: 1px solid var(--p-yellow-200, #fde68a);
  border-radius: 0.375rem;
  padding: 0.5rem 0.75rem;
  color: var(--p-yellow-800, #92400e);
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 1rem 0;
  max-width: 48rem;
}
.year-end-closing-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.year-end-closing-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.year-end-closing-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.year-end-closing-detail__executed {
  color: var(--p-green-700, #15803d);
  margin: 1rem 0;
}
</style>
