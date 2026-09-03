<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputNumber from 'primevue/inputnumber'
import { customerInvoicesApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import type { CustomerInvoiceDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const invoice = ref<CustomerInvoiceDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showCollectionDialog = ref(false)
const collectionForm = reactive({ amount: null as number | null })

const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  invoice.value = await customerInvoicesApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await customerInvoicesApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Customer Invoice. It must still be Draft.'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!invoice.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(invoice.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!invoice.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(invoice.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function recordCollection() {
  busy.value = true
  errorMessage.value = null
  try {
    await customerInvoicesApi.recordCollection(id, { amount: collectionForm.amount ?? 0 })
    showCollectionDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to record Collection. It must not exceed the Outstanding Amount.'
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  errorMessage.value = null
  try {
    await customerInvoicesApi.cancel(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to cancel Customer Invoice. It must be Draft or Rejected.'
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
  <div v-if="invoice" class="customer-invoice-detail">
    <div class="customer-invoice-detail__header">
      <h1>{{ invoice.invoiceNumber }}</h1>
      <Tag :value="invoice.status" :severity="statusSeverity(invoice.status)" />
      <Tag :value="`Match: ${invoice.matchStatus}`" severity="secondary" />
    </div>

    <p v-if="errorMessage" class="customer-invoice-detail__error">{{ errorMessage }}</p>

    <dl class="customer-invoice-detail__meta">
      <dt>Customer</dt>
      <dd>{{ invoice.customerId }}</dd>
      <dt>Invoice Request</dt>
      <dd>{{ invoice.invoiceRequestId ?? '-' }}</dd>
      <dt>Invoice Date / Due Date</dt>
      <dd>{{ invoice.invoiceDate }} / {{ invoice.dueDate }}</dd>
      <dt>Description</dt>
      <dd>{{ invoice.description }}</dd>
      <dt>Voucher</dt>
      <dd>
        <router-link v-if="invoice.voucherId" :to="`/finance/vouchers/${invoice.voucherId}`">{{ invoice.voucherId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Total / Received / Outstanding</dt>
      <dd>{{ invoice.totalAmount }} / {{ invoice.receivedAmount }} / {{ invoice.outstandingAmount }}</dd>
      <dt>Collection Status</dt>
      <dd>{{ invoice.collectionStatus }}</dd>
      <template v-if="invoice.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ invoice.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="customer-invoice-detail__actions">
      <Button
        v-if="invoice.status === 'Draft' && auth.hasPermission('Finance.CustomerInvoice.Submit')"
        label="Submit for Approval"
        :loading="busy"
        @click="submit"
      />
      <template v-if="invoice.status === 'PendingApproval' && invoice.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="invoice.status === 'Approved' && invoice.outstandingAmount > 0 && auth.hasPermission('Finance.CustomerInvoice.RecordCollection')"
        label="Record Collection"
        severity="success"
        :loading="busy"
        @click="showCollectionDialog = true"
      />
      <Button
        v-if="['Draft', 'Rejected'].includes(invoice.status) && auth.hasPermission('Finance.CustomerInvoice.Cancel')"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <h2>Lines</h2>
    <DataTable :value="invoice.lines" dataKey="id">
      <Column field="accountId" header="Account Id" />
      <Column field="amount" header="Amount" />
      <Column header="Description">
        <template #body="{ data }">{{ data.description ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCollectionDialog" header="Record Collection" modal :style="{ width: '24rem' }">
      <label for="amount">Amount</label>
      <InputNumber id="amount" v-model="collectionForm.amount" mode="decimal" :minFractionDigits="2" />
      <template #footer>
        <Button label="Cancel" text @click="showCollectionDialog = false" />
        <Button label="Record Collection" :loading="busy" @click="recordCollection" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRejectDialog" header="Reject Customer Invoice" modal :style="{ width: '26rem' }">
      <label for="rejectReason">Reason</label>
      <input id="rejectReason" v-model="rejectReason" class="customer-invoice-detail__reject-input" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.CustomerInvoice" :entity-id="id" />
  </div>
</template>

<style scoped>
.customer-invoice-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.customer-invoice-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.customer-invoice-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.customer-invoice-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.customer-invoice-detail__reject-input {
  width: 100%;
  padding: 0.5rem;
  margin-top: 0.25rem;
}
</style>
