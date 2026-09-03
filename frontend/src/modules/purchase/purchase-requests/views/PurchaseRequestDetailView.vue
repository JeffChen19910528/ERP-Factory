<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import { purchaseRequestsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { PurchaseRequestDto } from '../types'

const route = useRoute()
const purchaseRequest = ref<PurchaseRequestDto | null>(null)
const busy = ref(false)
const showRejectDialog = ref(false)
const rejectReason = ref('')

const id = route.params.id as string

async function load() {
  purchaseRequest.value = await purchaseRequestsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await purchaseRequestsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await purchaseRequestsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!purchaseRequest.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(purchaseRequest.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!purchaseRequest.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(purchaseRequest.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="purchaseRequest" class="purchase-request-detail">
    <div class="purchase-request-detail__header">
      <h1>{{ purchaseRequest.code }}</h1>
      <Tag :value="purchaseRequest.status" />
    </div>

    <dl class="purchase-request-detail__meta">
      <dt>Priority</dt>
      <dd>{{ purchaseRequest.priority }}</dd>
      <dt>Required Date</dt>
      <dd>{{ purchaseRequest.requiredDate }}</dd>
      <dt>Requested By</dt>
      <dd>{{ purchaseRequest.requestedByName }}</dd>
      <dt>Cost Center</dt>
      <dd>{{ purchaseRequest.costCenter ?? '-' }}</dd>
      <dt>Budget Reference</dt>
      <dd>{{ purchaseRequest.budgetReference ?? '-' }}</dd>
    </dl>

    <DataTable :value="purchaseRequest.lines">
      <Column field="productId" header="Product" />
      <Column field="description" header="Description" />
      <Column field="quantity" header="Qty" />
      <Column field="warehouseId" header="Warehouse" />
    </DataTable>

    <div class="purchase-request-detail__actions">
      <Button v-if="purchaseRequest.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="purchaseRequest.status === 'Submitted' && purchaseRequest.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="!['Rejected', 'Cancelled'].includes(purchaseRequest.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <Dialog v-model:visible="showRejectDialog" header="Reject Purchase Request" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Reject" severity="danger" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Purchase.PurchaseRequest" :entity-id="id" />
  </div>
</template>

<style scoped>
.purchase-request-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.purchase-request-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.purchase-request-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
