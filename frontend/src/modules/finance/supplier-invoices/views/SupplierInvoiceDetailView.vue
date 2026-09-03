<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputNumber from 'primevue/inputnumber'
import { supplierInvoicesApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import type { SupplierInvoiceDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const invoice = ref<SupplierInvoiceDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showPaymentDialog = ref(false)
const paymentForm = reactive({ amount: null as number | null })

const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  invoice.value = await supplierInvoicesApi.getById(id)
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await supplierInvoicesApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Supplier Invoice. It must still be Draft.'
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

async function recordPayment() {
  busy.value = true
  errorMessage.value = null
  try {
    await supplierInvoicesApi.recordPayment(id, { amount: paymentForm.amount ?? 0 })
    showPaymentDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to record Payment. It must not exceed the Outstanding Amount.'
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  errorMessage.value = null
  try {
    await supplierInvoicesApi.cancel(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to cancel Supplier Invoice. It must be Draft or Rejected.'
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
  <div v-if="invoice" class="supplier-invoice-detail">
    <div class="supplier-invoice-detail__header">
      <h1>{{ invoice.invoiceNumber }}</h1>
      <Tag :value="invoice.status" :severity="statusSeverity(invoice.status)" />
      <Tag :value="`Match: ${invoice.matchStatus}`" severity="secondary" />
    </div>

    <p v-if="errorMessage" class="supplier-invoice-detail__error">{{ errorMessage }}</p>

    <dl class="supplier-invoice-detail__meta">
      <dt>Supplier</dt>
      <dd>{{ invoice.supplierId }}</dd>
      <dt>Purchase Order</dt>
      <dd>
        <router-link v-if="invoice.purchaseOrderId" :to="`/purchase/purchase-orders/${invoice.purchaseOrderId}`">
          {{ invoice.purchaseOrderId }}
        </router-link>
        <span v-else>-</span>
      </dd>
      <dt>Goods Receipt</dt>
      <dd>{{ invoice.goodsReceiptId ?? '-' }}</dd>
      <dt>Invoice Date / Due Date</dt>
      <dd>{{ invoice.invoiceDate }} / {{ invoice.dueDate }}</dd>
      <dt>Description</dt>
      <dd>{{ invoice.description }}</dd>
      <dt>Voucher</dt>
      <dd>
        <router-link v-if="invoice.voucherId" :to="`/finance/vouchers/${invoice.voucherId}`">{{ invoice.voucherId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Total / Paid / Outstanding</dt>
      <dd>{{ invoice.totalAmount }} / {{ invoice.paidAmount }} / {{ invoice.outstandingAmount }}</dd>
      <dt>Payment Status</dt>
      <dd>{{ invoice.paymentStatus }}</dd>
      <template v-if="invoice.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ invoice.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="supplier-invoice-detail__actions">
      <Button
        v-if="invoice.status === 'Draft' && auth.hasPermission('Finance.SupplierInvoice.Submit')"
        label="Submit for Approval"
        :loading="busy"
        @click="submit"
      />
      <template v-if="invoice.status === 'PendingApproval' && invoice.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="invoice.status === 'Approved' && invoice.outstandingAmount > 0 && auth.hasPermission('Finance.SupplierInvoice.RecordPayment')"
        label="Record Payment"
        severity="success"
        :loading="busy"
        @click="showPaymentDialog = true"
      />
      <Button
        v-if="['Draft', 'Rejected'].includes(invoice.status) && auth.hasPermission('Finance.SupplierInvoice.Cancel')"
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

    <Dialog v-model:visible="showPaymentDialog" header="Record Payment" modal :style="{ width: '24rem' }">
      <label for="amount">Amount</label>
      <InputNumber id="amount" v-model="paymentForm.amount" mode="decimal" :minFractionDigits="2" />
      <template #footer>
        <Button label="Cancel" text @click="showPaymentDialog = false" />
        <Button label="Record Payment" :loading="busy" @click="recordPayment" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRejectDialog" header="Reject Supplier Invoice" modal :style="{ width: '26rem' }">
      <label for="rejectReason">Reason</label>
      <input id="rejectReason" v-model="rejectReason" class="supplier-invoice-detail__reject-input" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.SupplierInvoice" :entity-id="id" />
  </div>
</template>

<style scoped>
.supplier-invoice-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.supplier-invoice-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.supplier-invoice-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.supplier-invoice-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.supplier-invoice-detail__reject-input {
  width: 100%;
  padding: 0.5rem;
  margin-top: 0.25rem;
}
</style>
