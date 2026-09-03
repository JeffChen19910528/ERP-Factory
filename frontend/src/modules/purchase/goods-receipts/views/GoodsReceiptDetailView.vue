<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { goodsReceiptsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { GoodsReceiptDto, GoodsReceiptInspectionStatusValue } from '../types'

const route = useRoute()
const router = useRouter()
const receipt = ref<GoodsReceiptDto | null>(null)
const busy = ref(false)

const inspectionOptions = [
  { label: 'Pending', value: 0 },
  { label: 'Passed', value: 1 },
  { label: 'Failed', value: 2 }
]
const selectedInspection = ref<GoodsReceiptInspectionStatusValue>(0)

const id = route.params.id as string

async function load() {
  receipt.value = await goodsReceiptsApi.getById(id)
}

async function recordInspection() {
  busy.value = true
  try {
    await goodsReceiptsApi.recordInspection(id, { inspectionStatus: selectedInspection.value })
    await load()
  } finally {
    busy.value = false
  }
}

async function submit() {
  busy.value = true
  try {
    await goodsReceiptsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await goodsReceiptsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!receipt.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(receipt.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!receipt.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(receipt.value.workflowInstanceId, 'Rejected')
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="receipt" class="goods-receipt-detail">
    <div class="goods-receipt-detail__header">
      <h1>{{ receipt.code }}</h1>
      <Tag :value="receipt.status" />
    </div>

    <dl class="goods-receipt-detail__meta">
      <dt>Purchase Order</dt>
      <dd>
        <router-link :to="`/purchase/purchase-orders/${receipt.purchaseOrderId}`">{{ receipt.purchaseOrderId }}</router-link>
      </dd>
      <dt>Receiver</dt>
      <dd>{{ receipt.receiverName }}</dd>
      <dt>Receipt Date</dt>
      <dd>{{ receipt.receiptDate }}</dd>
      <dt>Inspection Status</dt>
      <dd>{{ receipt.inspectionStatus }}</dd>
      <dt>Remark</dt>
      <dd>{{ receipt.remark ?? '-' }}</dd>
    </dl>

    <h2>Lines</h2>
    <DataTable :value="receipt.lines">
      <Column field="productId" header="Product" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="quantity" header="Qty" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
    </DataTable>

    <div v-if="receipt.status === 'Draft'" class="goods-receipt-detail__inspection">
      <h2>Record Inspection</h2>
      <Select v-model="selectedInspection" :options="inspectionOptions" optionLabel="label" optionValue="value" />
      <Button label="Save Inspection" :loading="busy" @click="recordInspection" />
    </div>

    <div class="goods-receipt-detail__actions">
      <Button v-if="receipt.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="receipt.status === 'Submitted' && receipt.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
      <Button
        v-if="['Draft', 'Submitted'].includes(receipt.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
      <Button
        label="Receipt History for this Order"
        severity="info"
        text
        @click="router.push(`/purchase/purchase-orders/${receipt!.purchaseOrderId}/goods-receipts`)"
      />
    </div>

    <AttachmentPanel entity-type="Purchase.GoodsReceipt" :entity-id="id" />
  </div>
</template>

<style scoped>
.goods-receipt-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.goods-receipt-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.goods-receipt-detail__inspection {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin-top: 1rem;
}
.goods-receipt-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
