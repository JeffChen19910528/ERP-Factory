<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputNumber from 'primevue/inputnumber'
import { cycleCountPlansApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { CycleCountPlanDto } from '../types'

const route = useRoute()
const plan = ref<CycleCountPlanDto | null>(null)
const busy = ref(false)
const countedQuantityByTask = reactive<Record<string, number>>({})

const id = route.params.id as string

async function load() {
  plan.value = await cycleCountPlansApi.getById(id)
}

async function recordCount(taskId: string) {
  const countedQuantity = countedQuantityByTask[taskId]
  if (countedQuantity === undefined || countedQuantity === null) return
  busy.value = true
  try {
    await cycleCountPlansApi.recordPhysicalCount(id, taskId, { countedQuantity })
    await load()
  } finally {
    busy.value = false
  }
}

async function requestRecount(taskId: string) {
  busy.value = true
  try {
    await cycleCountPlansApi.requestRecount(id, taskId)
    await load()
  } finally {
    busy.value = false
  }
}

async function submit() {
  busy.value = true
  try {
    await cycleCountPlansApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function complete() {
  busy.value = true
  try {
    await cycleCountPlansApi.complete(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await cycleCountPlansApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!plan.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(plan.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!plan.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(plan.value.workflowInstanceId, 'Rejected')
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="plan" class="cycle-count-detail">
    <div class="cycle-count-detail__header">
      <h1>{{ plan.code }}</h1>
      <Tag :value="plan.status" />
    </div>

    <dl class="cycle-count-detail__meta">
      <dt>Warehouse</dt>
      <dd>{{ plan.warehouseId }}</dd>
      <dt>Plan Date</dt>
      <dd>{{ plan.planDate }}</dd>
      <dt>Planned By</dt>
      <dd>{{ plan.plannedByName }}</dd>
      <dt>Remark</dt>
      <dd>{{ plan.remark ?? '-' }}</dd>
    </dl>

    <h2>Tasks</h2>
    <p class="cycle-count-detail__hint">
      System Quantity is frozen at Create time. Variance is calculated automatically once a Physical Count is
      recorded - Cycle Count never modifies stock directly; an Inventory Adjustment is only posted once the
      Plan is Approved and Completed.
    </p>
    <DataTable :value="plan.tasks">
      <Column field="productId" header="Product" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
      <Column field="systemQuantity" header="System Qty" />
      <Column field="countedQuantity" header="Counted Qty" />
      <Column field="variance" header="Variance" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
      <Column field="recountCount" header="Recounts" />
      <Column header="Action">
        <template #body="{ data }">
          <div v-if="plan.status === 'Draft' && data.status === 'Pending'" class="cycle-count-detail__count-input">
            <InputNumber v-model="countedQuantityByTask[data.id]" placeholder="Counted Qty" />
            <Button label="Record" size="small" :loading="busy" @click="recordCount(data.id)" />
          </div>
          <Button
            v-else-if="plan.status === 'Draft' && data.status === 'Counted'"
            label="Request Recount"
            size="small"
            severity="secondary"
            text
            :loading="busy"
            @click="requestRecount(data.id)"
          />
        </template>
      </Column>
    </DataTable>

    <div class="cycle-count-detail__actions">
      <Button v-if="plan.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="plan.status === 'Submitted' && plan.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
      <Button
        v-if="plan.status === 'Approved'"
        label="Complete (post Inventory Adjustments)"
        severity="success"
        :loading="busy"
        @click="complete"
      />
      <Button
        v-if="['Draft', 'Submitted', 'Approved'].includes(plan.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
      <router-link :to="`/inventory/cycle-counts/${id}/count-sheet`">
        <Button label="View Count Sheet" severity="secondary" outlined />
      </router-link>
    </div>

    <AttachmentPanel entity-type="Inventory.CycleCountPlan" :entity-id="id" />
  </div>
</template>

<style scoped>
.cycle-count-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.cycle-count-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.cycle-count-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.cycle-count-detail__count-input {
  display: flex;
  gap: 0.5rem;
  align-items: center;
}
.cycle-count-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
  align-items: center;
}
</style>
