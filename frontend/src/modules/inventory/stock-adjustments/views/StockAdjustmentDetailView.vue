<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { stockAdjustmentsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { StockAdjustmentDto } from '../types'

const route = useRoute()
const adjustment = ref<StockAdjustmentDto | null>(null)
const busy = ref(false)

const id = route.params.id as string

async function load() {
  adjustment.value = await stockAdjustmentsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await stockAdjustmentsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function complete() {
  busy.value = true
  try {
    await stockAdjustmentsApi.complete(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await stockAdjustmentsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!adjustment.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(adjustment.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!adjustment.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(adjustment.value.workflowInstanceId, 'Rejected')
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="adjustment" class="stock-adjustment-detail">
    <div class="stock-adjustment-detail__header">
      <h1>{{ adjustment.code }}</h1>
      <Tag :value="adjustment.status" />
    </div>

    <dl class="stock-adjustment-detail__meta">
      <dt>Reason</dt>
      <dd>{{ adjustment.reason }}</dd>
      <dt>Reference Document</dt>
      <dd>{{ adjustment.referenceDocumentType ?? '-' }} {{ adjustment.referenceDocumentId ?? '' }}</dd>
      <dt>Requested By</dt>
      <dd>{{ adjustment.requestedByName }}</dd>
      <dt>Remark</dt>
      <dd>{{ adjustment.remark ?? '-' }}</dd>
    </dl>

    <h2>Lines</h2>
    <p class="stock-adjustment-detail__hint">
      Stock is never modified directly - an Inventory Adjustment is only posted through the Inventory
      Posting Service once Approved and Completed.
    </p>
    <DataTable :value="adjustment.lines">
      <Column field="productId" header="Product" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
      <Column field="direction" header="Direction">
        <template #body="{ data }">
          <Tag :value="data.direction" :severity="data.direction === 'Positive' ? 'success' : 'danger'" />
        </template>
      </Column>
      <Column field="quantity" header="Quantity" />
      <Column field="remark" header="Remark" />
    </DataTable>

    <div class="stock-adjustment-detail__actions">
      <Button v-if="adjustment.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="adjustment.status === 'Submitted' && adjustment.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
      <Button
        v-if="adjustment.status === 'Approved'"
        label="Complete (post to Inventory)"
        severity="success"
        :loading="busy"
        @click="complete"
      />
      <Button
        v-if="['Draft', 'Submitted', 'Approved'].includes(adjustment.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <AttachmentPanel entity-type="Inventory.StockAdjustment" :entity-id="id" />
  </div>
</template>

<style scoped>
.stock-adjustment-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.stock-adjustment-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.stock-adjustment-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.stock-adjustment-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
