<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { invoiceRequestsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import type { InvoiceRequestDto } from '../types'

/**
 * Approve/Reject go through the Workflow module's own instance API using this request's own
 * `workflowInstanceId` - there is no Approve/Reject endpoint on InvoiceRequestsController, the same
 * pattern QuotationDetailView/SalesReturnDetailView established.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const invoiceRequest = ref<InvoiceRequestDto | null>(null)
const busy = ref(false)
const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  invoiceRequest.value = await invoiceRequestsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await invoiceRequestsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await invoiceRequestsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!invoiceRequest.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(invoiceRequest.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!invoiceRequest.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(invoiceRequest.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="invoiceRequest" class="invoice-request-detail">
    <div class="invoice-request-detail__header">
      <h1>{{ invoiceRequest.code }}</h1>
      <Tag :value="invoiceRequest.status" />
    </div>

    <dl class="invoice-request-detail__meta">
      <dt>{{ t('invoiceRequest.requestedAmount') }}</dt>
      <dd>{{ invoiceRequest.requestedAmount }}</dd>
      <dt>{{ t('invoiceRequest.salesOrder') }}</dt>
      <dd>{{ invoiceRequest.salesOrderId }}</dd>
      <dt>{{ t('invoiceRequest.shipment') }}</dt>
      <dd>{{ invoiceRequest.shipmentId }}</dd>
    </dl>

    <DataTable :value="invoiceRequest.lines">
      <Column field="productId" :header="t('invoiceRequest.product')" />
      <Column field="quantity" :header="t('invoiceRequest.quantity')" />
      <Column field="unitPrice" :header="t('invoiceRequest.unitPrice')" />
      <Column field="lineAmount" :header="t('invoiceRequest.lineAmount')" />
    </DataTable>

    <div class="invoice-request-detail__actions">
      <Button
        v-if="invoiceRequest.status === 'Draft' && auth.hasPermission('Sales.InvoiceRequest.Submit')"
        :label="t('invoiceRequest.submit')"
        :loading="busy"
        @click="submit"
      />
      <template v-if="invoiceRequest.status === 'Submitted' && invoiceRequest.workflowInstanceId">
        <Button :label="t('invoiceRequest.approve')" severity="success" :loading="busy" @click="approve" />
        <Button :label="t('invoiceRequest.reject')" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="!['Approved', 'Rejected', 'Cancelled'].includes(invoiceRequest.status) && auth.hasPermission('Sales.InvoiceRequest.Cancel')"
        :label="t('invoiceRequest.cancel')"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <Dialog v-model:visible="showRejectDialog" :header="t('invoiceRequest.reject')" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button :label="t('invoiceRequest.reject')" severity="danger" @click="reject" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.invoice-request-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.invoice-request-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.invoice-request-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
