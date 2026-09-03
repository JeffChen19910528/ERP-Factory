<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { purchaseReturnsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { PurchaseReturnDto } from '../types'

const route = useRoute()
const purchaseReturn = ref<PurchaseReturnDto | null>(null)
const busy = ref(false)

const id = route.params.id as string

async function load() {
  purchaseReturn.value = await purchaseReturnsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await purchaseReturnsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function complete() {
  busy.value = true
  try {
    await purchaseReturnsApi.complete(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await purchaseReturnsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!purchaseReturn.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(purchaseReturn.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!purchaseReturn.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(purchaseReturn.value.workflowInstanceId, 'Rejected')
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="purchaseReturn" class="purchase-return-detail">
    <div class="purchase-return-detail__header">
      <h1>{{ purchaseReturn.code }}</h1>
      <Tag :value="purchaseReturn.status" />
    </div>

    <dl class="purchase-return-detail__meta">
      <dt>Goods Receipt</dt>
      <dd>
        <router-link :to="`/purchase/goods-receipts/${purchaseReturn.goodsReceiptId}`">{{ purchaseReturn.goodsReceiptId }}</router-link>
      </dd>
      <dt>Purchase Order</dt>
      <dd>
        <router-link :to="`/purchase/purchase-orders/${purchaseReturn.purchaseOrderId}`">{{ purchaseReturn.purchaseOrderId }}</router-link>
      </dd>
      <dt>Supplier</dt>
      <dd>{{ purchaseReturn.supplierId }}</dd>
      <dt>Return Reason</dt>
      <dd>{{ purchaseReturn.returnReason }}</dd>
      <dt>Return Date</dt>
      <dd>{{ purchaseReturn.returnDate }}</dd>
      <dt>Remark</dt>
      <dd>{{ purchaseReturn.remark ?? '-' }}</dd>
    </dl>

    <h2>Lines</h2>
    <DataTable :value="purchaseReturn.lines">
      <Column field="productId" header="Product" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="quantity" header="Return Qty" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
    </DataTable>

    <div class="purchase-return-detail__actions">
      <Button v-if="purchaseReturn.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="purchaseReturn.status === 'Submitted' && purchaseReturn.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
      <Button
        v-if="purchaseReturn.status === 'Approved'"
        label="Complete Return (post to Inventory)"
        severity="success"
        :loading="busy"
        @click="complete"
      />
      <Button
        v-if="['Draft', 'Submitted', 'Approved'].includes(purchaseReturn.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <AttachmentPanel entity-type="Purchase.PurchaseReturn" :entity-id="id" />
  </div>
</template>

<style scoped>
.purchase-return-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.purchase-return-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.purchase-return-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
