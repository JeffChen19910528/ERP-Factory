<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { vouchersApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import type { VoucherDto } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const voucher = ref<VoucherDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showReverseDialog = ref(false)
const reverseForm = reactive({ reversalPostingDateInput: new Date() })

const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  voucher.value = await vouchersApi.getById(id)
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await vouchersApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Voucher. It must still be Draft.'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!voucher.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(voucher.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!voucher.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(voucher.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function reverse() {
  busy.value = true
  errorMessage.value = null
  try {
    const reversalId = await vouchersApi.reverse(id, {
      reversalPostingDate: toIsoDate(reverseForm.reversalPostingDateInput) ?? todayIso()
    })
    showReverseDialog.value = false
    router.push({ name: 'finance-voucher-detail', params: { id: reversalId } })
  } catch {
    errorMessage.value = 'Failed to reverse Voucher. It must be Posted.'
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'PendingApproval':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Reversed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="voucher" class="voucher-detail">
    <div class="voucher-detail__header">
      <h1>{{ voucher.voucherNumber }}</h1>
      <Tag :value="voucher.status" :severity="statusSeverity(voucher.status)" />
    </div>

    <p v-if="errorMessage" class="voucher-detail__error">{{ errorMessage }}</p>

    <dl class="voucher-detail__meta">
      <dt>Voucher Type</dt>
      <dd>{{ voucher.voucherType }}</dd>
      <dt>Fiscal Period</dt>
      <dd>{{ voucher.fiscalPeriodId }}</dd>
      <dt>Posting Date</dt>
      <dd>{{ voucher.postingDate }}</dd>
      <dt>Description</dt>
      <dd>{{ voucher.description }}</dd>
      <dt>Source Reference</dt>
      <dd>{{ voucher.sourceReferenceType ? `${voucher.sourceReferenceType} / ${voucher.sourceReferenceId}` : '-' }}</dd>
      <dt>Journal Entry</dt>
      <dd>
        <router-link v-if="voucher.journalEntryId" :to="`/finance/journal-entries/${voucher.journalEntryId}`">
          {{ voucher.journalEntryId }}
        </router-link>
        <span v-else>-</span>
      </dd>
      <dt>Total Debit / Credit</dt>
      <dd>{{ voucher.totalDebit }} / {{ voucher.totalCredit }}</dd>
      <template v-if="voucher.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ voucher.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="voucher-detail__actions">
      <Button
        v-if="voucher.status === 'Draft' && auth.hasPermission('Finance.Voucher.Submit')"
        label="Submit for Approval"
        :loading="busy"
        @click="submit"
      />
      <template v-if="voucher.status === 'PendingApproval' && voucher.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="voucher.status === 'Posted' && auth.hasPermission('Finance.Voucher.Reverse')"
        label="Reverse"
        severity="danger"
        text
        :loading="busy"
        @click="showReverseDialog = true"
      />
    </div>

    <h2>Lines</h2>
    <DataTable :value="voucher.lines" dataKey="id">
      <Column field="accountId" header="Account Id" />
      <Column field="debitAmount" header="Debit" />
      <Column field="creditAmount" header="Credit" />
      <Column header="Currency">
        <template #body="{ data }">{{ data.currencyId ?? '-' }}</template>
      </Column>
      <Column header="Description">
        <template #body="{ data }">{{ data.description ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showRejectDialog" header="Reject Voucher" modal :style="{ width: '26rem' }">
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReverseDialog" header="Reverse Voucher" modal :style="{ width: '26rem' }">
      <p class="voucher-detail__hint">
        Reversing creates a new, separate Posted Voucher (and its own reversing Journal Entry) with every
        Debit/Credit swapped. This Voucher itself becomes Reversed - its own Lines are never mutated.
      </p>
      <div class="voucher-detail__field">
        <label for="reversalPostingDate">Reversal Posting Date</label>
        <DatePicker id="reversalPostingDate" v-model="reverseForm.reversalPostingDateInput" showIcon />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showReverseDialog = false" />
        <Button label="Reverse" severity="danger" :loading="busy" @click="reverse" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.Voucher" :entity-id="id" />
  </div>
</template>

<style scoped>
.voucher-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.voucher-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.voucher-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.voucher-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.voucher-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 24rem;
}
.voucher-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
