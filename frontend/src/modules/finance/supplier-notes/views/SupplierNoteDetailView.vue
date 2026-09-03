<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import { supplierNotesApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import type { SupplierNoteDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const note = ref<SupplierNoteDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  note.value = await supplierNotesApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await supplierNotesApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Supplier Note. It must still be Draft.'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!note.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(note.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!note.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(note.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Approved':
      return 'success'
    case 'PendingApproval':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Cancelled':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="note" class="supplier-note-detail">
    <div class="supplier-note-detail__header">
      <h1>{{ note.noteNumber }}</h1>
      <Tag :value="note.noteType" severity="secondary" />
      <Tag :value="note.status" :severity="statusSeverity(note.status)" />
    </div>

    <p v-if="errorMessage" class="supplier-note-detail__error">{{ errorMessage }}</p>

    <dl class="supplier-note-detail__meta">
      <dt>Supplier Invoice</dt>
      <dd><router-link :to="`/finance/supplier-invoices/${note.supplierInvoiceId}`">{{ note.supplierInvoiceId }}</router-link></dd>
      <dt>Posting Date</dt>
      <dd>{{ note.postingDate }}</dd>
      <dt>Description</dt>
      <dd>{{ note.description }}</dd>
      <dt>Voucher</dt>
      <dd>
        <router-link v-if="note.voucherId" :to="`/finance/vouchers/${note.voucherId}`">{{ note.voucherId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Total Amount</dt>
      <dd>{{ note.totalAmount }}</dd>
      <template v-if="note.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ note.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="supplier-note-detail__actions">
      <Button
        v-if="note.status === 'Draft' && auth.hasPermission('Finance.SupplierNote.Submit')"
        label="Submit for Approval"
        :loading="busy"
        @click="submit"
      />
      <template v-if="note.status === 'PendingApproval' && note.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
    </div>

    <h2>Lines</h2>
    <DataTable :value="note.lines" dataKey="id">
      <Column field="accountId" header="Account Id" />
      <Column field="amount" header="Amount" />
      <Column header="Description">
        <template #body="{ data }">{{ data.description ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showRejectDialog" header="Reject Supplier Note" modal :style="{ width: '26rem' }">
      <label for="rejectReason">Reason</label>
      <input id="rejectReason" v-model="rejectReason" class="supplier-note-detail__reject-input" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.SupplierNote" :entity-id="id" />
  </div>
</template>

<style scoped>
.supplier-note-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.supplier-note-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.supplier-note-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.supplier-note-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.supplier-note-detail__reject-input {
  width: 100%;
  padding: 0.5rem;
  margin-top: 0.25rem;
}
</style>
