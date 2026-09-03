<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { stockTransfersApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { StockTransferDto } from '../types'

const route = useRoute()
const transfer = ref<StockTransferDto | null>(null)
const busy = ref(false)

const id = route.params.id as string

async function load() {
  transfer.value = await stockTransfersApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await stockTransfersApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function complete() {
  busy.value = true
  try {
    await stockTransfersApi.complete(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await stockTransfersApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!transfer.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(transfer.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!transfer.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(transfer.value.workflowInstanceId, 'Rejected')
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="transfer" class="stock-transfer-detail">
    <div class="stock-transfer-detail__header">
      <h1>{{ transfer.code }}</h1>
      <Tag :value="transfer.status" />
    </div>

    <dl class="stock-transfer-detail__meta">
      <dt>Source Warehouse</dt>
      <dd>{{ transfer.sourceWarehouseId }}</dd>
      <dt>Destination Warehouse</dt>
      <dd>{{ transfer.destinationWarehouseId }}</dd>
      <dt>Transfer Reason</dt>
      <dd>{{ transfer.transferReason }}</dd>
      <dt>Transfer Date</dt>
      <dd>{{ transfer.transferDate }}</dd>
      <dt>Requested By</dt>
      <dd>{{ transfer.requestedByName }}</dd>
      <dt>Remark</dt>
      <dd>{{ transfer.remark ?? '-' }}</dd>
    </dl>

    <h2>Lines</h2>
    <p class="stock-transfer-detail__hint">
      Stock is never modified directly - a Goods Issue at the Source Warehouse and a Goods Receipt at the
      Destination Warehouse are only posted through the Inventory Posting Service once Approved and
      Completed.
    </p>
    <DataTable :value="transfer.lines">
      <Column field="productId" header="Product" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
      <Column field="sourceZoneCode" header="Source Zone" />
      <Column field="destinationZoneCode" header="Destination Zone" />
      <Column field="quantity" header="Quantity" />
      <Column field="remark" header="Remark" />
    </DataTable>

    <div class="stock-transfer-detail__actions">
      <Button v-if="transfer.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="transfer.status === 'Submitted' && transfer.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
      <Button
        v-if="transfer.status === 'Approved'"
        label="Complete (post to Inventory)"
        severity="success"
        :loading="busy"
        @click="complete"
      />
      <Button
        v-if="['Draft', 'Submitted', 'Approved'].includes(transfer.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <AttachmentPanel entity-type="Inventory.StockTransfer" :entity-id="id" />
  </div>
</template>

<style scoped>
.stock-transfer-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.stock-transfer-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.stock-transfer-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.stock-transfer-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
