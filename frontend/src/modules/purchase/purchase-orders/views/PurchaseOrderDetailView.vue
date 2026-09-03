<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { purchaseOrdersApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { PurchaseOrderDto } from '../types'

const route = useRoute()
const router = useRouter()
const order = ref<PurchaseOrderDto | null>(null)
const busy = ref(false)

const showReviseDialog = ref(false)
const newExpectedDeliveryDate = ref(new Date(new Date().setDate(new Date().getDate() + 14)))

const showRejectDialog = ref(false)
const rejectReason = ref('')

const id = route.params.id as string

async function load() {
  order.value = await purchaseOrdersApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await purchaseOrdersApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await purchaseOrdersApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!order.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(order.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!order.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(order.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function revise() {
  busy.value = true
  try {
    const newId = await purchaseOrdersApi.revise(id, {
      newExpectedDeliveryDate: newExpectedDeliveryDate.value.toISOString().slice(0, 10)
    })
    showReviseDialog.value = false
    router.push(`/purchase/purchase-orders/${newId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="order" class="purchase-order-detail">
    <div class="purchase-order-detail__header">
      <h1>{{ order.code }}</h1>
      <Tag :value="order.status" />
    </div>

    <dl class="purchase-order-detail__meta">
      <dt>Source</dt>
      <dd>
        <router-link v-if="order.sourceSupplierQuotationId" :to="`/purchase/supplier-quotations/${order.sourceSupplierQuotationId}`">
          Supplier Quotation {{ order.sourceSupplierQuotationId }}
        </router-link>
        <span v-else>Manual</span>
      </dd>
      <dt>Supplier</dt>
      <dd>{{ order.supplierId }}</dd>
      <dt>Buyer</dt>
      <dd>{{ order.buyerName }}</dd>
      <dt>Expected Delivery Date</dt>
      <dd>{{ order.expectedDeliveryDate }}</dd>
      <dt>Incoterms</dt>
      <dd>{{ order.incoterms ?? '-' }}</dd>
      <dt>Payment Terms</dt>
      <dd>{{ order.paymentTerms ?? '-' }}</dd>
      <dt>Currency</dt>
      <dd>{{ order.currencyId }} @ {{ order.exchangeRate }}</dd>
      <template v-if="order.previousPurchaseOrderId">
        <dt>Revised From</dt>
        <dd>
          <router-link :to="`/purchase/purchase-orders/${order.previousPurchaseOrderId}`">{{ order.previousPurchaseOrderId }}</router-link>
        </dd>
      </template>
    </dl>

    <h2>Lines</h2>
    <DataTable :value="order.lines">
      <Column field="productId" header="Product" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="quantity" header="Ordered Qty" />
      <Column field="receivedQuantity" header="Received Qty" />
      <Column field="outstandingQuantity" header="Outstanding Qty" />
      <Column field="unitPrice" header="Unit Price" />
      <Column field="discountPercentage" header="Discount %" />
      <Column field="taxProfileId" header="Tax Profile" />
      <Column field="lineTotal" header="Line Total" />
    </DataTable>

    <div class="purchase-order-detail__actions">
      <Button v-if="order.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="order.status === 'Submitted' && order.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="['Draft', 'Submitted', 'Approved'].includes(order.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
      <Button
        v-if="['Submitted', 'Approved', 'Rejected'].includes(order.status)"
        label="Revise"
        severity="secondary"
        :loading="busy"
        @click="showReviseDialog = true"
      />
    </div>

    <Dialog v-model:visible="showReviseDialog" header="Revise Purchase Order" modal>
      <label for="newExpectedDeliveryDate">New Expected Delivery Date</label>
      <DatePicker id="newExpectedDeliveryDate" v-model="newExpectedDeliveryDate" />
      <template #footer>
        <Button label="Create Revision" :loading="busy" @click="revise" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRejectDialog" header="Reject Purchase Order" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Purchase.PurchaseOrder" :entity-id="id" />
  </div>
</template>

<style scoped>
.purchase-order-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.purchase-order-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.purchase-order-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
