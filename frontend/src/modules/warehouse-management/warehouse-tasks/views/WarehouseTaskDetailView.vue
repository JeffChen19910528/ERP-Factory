<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { warehouseTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { WAREHOUSE_TASK_PRIORITIES, type WarehouseTaskDto, type WarehouseTaskHistoryEntryDto, type WarehouseTaskPriority } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const task = ref<WarehouseTaskDto | null>(null)
const history = ref<WarehouseTaskHistoryEntryDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const assigneeId = ref('')
const assigneeName = ref('')
const priority = ref<WarehouseTaskPriority>('Medium')

async function load() {
  const [taskResult, historyResult] = await Promise.all([warehouseTasksApi.getById(id), warehouseTasksApi.getHistory(id)])
  task.value = taskResult
  history.value = historyResult
  priority.value = taskResult.priority
}

async function runAction(action: () => Promise<void>) {
  busy.value = true
  errorMessage.value = null
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Task may have changed since it was loaded.'
  } finally {
    busy.value = false
  }
}

const assign = () => runAction(() => warehouseTasksApi.assign(id, assigneeId.value, assigneeName.value))
const changePriority = () => runAction(() => warehouseTasksApi.changePriority(id, priority.value))
const start = () => runAction(() => warehouseTasksApi.start(id))
const complete = () => runAction(() => warehouseTasksApi.complete(id))
const cancel = () => runAction(() => warehouseTasksApi.cancel(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Cancelled':
      return 'danger'
    case 'InProgress':
      return 'info'
    case 'Assigned':
      return 'warn'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="task" class="warehouse-task-detail">
    <div class="warehouse-task-detail__header">
      <h1>{{ task.taskType }} Task</h1>
      <Tag :value="task.status" :severity="statusSeverity(task.status)" />
    </div>

    <p v-if="errorMessage" class="warehouse-task-detail__error">{{ errorMessage }}</p>

    <dl class="warehouse-task-detail__meta">
      <dt>Warehouse</dt>
      <dd>{{ task.warehouseId }}</dd>
      <dt>Product</dt>
      <dd>{{ task.productId }}</dd>
      <dt>Quantity</dt>
      <dd>{{ task.quantity }}</dd>
      <dt>Lot / Batch</dt>
      <dd>{{ task.lotNumber ?? '-' }} / {{ task.batchNumber ?? '-' }}</dd>
      <dt>Source Bin</dt>
      <dd>{{ task.sourceBinId ?? '-' }}</dd>
      <dt>Destination Bin</dt>
      <dd>{{ task.destinationBinId ?? '-' }}</dd>
      <dt>Assigned To</dt>
      <dd>{{ task.assignedToUserName ?? '-' }}</dd>
      <dt>Source Document</dt>
      <dd>{{ task.sourceReferenceType ? `${task.sourceReferenceType} (${task.sourceReferenceId})` : '-' }}</dd>
      <dt>Remark</dt>
      <dd>{{ task.remark ?? '-' }}</dd>
    </dl>

    <div v-if="!['Completed', 'Cancelled'].includes(task.status)" class="warehouse-task-detail__actions">
      <div v-if="auth.hasPermission('WarehouseManagement.WarehouseTask.Assign')" class="warehouse-task-detail__action-row">
        <InputText v-model="assigneeId" placeholder="User Id" />
        <InputText v-model="assigneeName" placeholder="User Name" />
        <Button label="Assign" :loading="busy" @click="assign" />
      </div>

      <div v-if="auth.hasPermission('WarehouseManagement.WarehouseTask.ChangePriority')" class="warehouse-task-detail__action-row">
        <Select v-model="priority" :options="WAREHOUSE_TASK_PRIORITIES" />
        <Button label="Change Priority" text :loading="busy" @click="changePriority" />
      </div>

      <div class="warehouse-task-detail__action-row">
        <Button v-if="task.status === 'Assigned' && auth.hasPermission('WarehouseManagement.WarehouseTask.Start')" label="Start" :loading="busy" @click="start" />
        <Button v-if="task.status === 'InProgress' && auth.hasPermission('WarehouseManagement.WarehouseTask.Complete')" label="Complete" severity="success" :loading="busy" @click="complete" />
        <Button v-if="auth.hasPermission('WarehouseManagement.WarehouseTask.Cancel')" label="Cancel Task" severity="danger" text :loading="busy" @click="cancel" />
      </div>
    </div>

    <h2>History</h2>
    <p class="warehouse-task-detail__hint">Every transition this Task has gone through, in order.</p>
    <DataTable :value="history">
      <Column field="occurredAt" header="Occurred At" />
      <Column field="eventType" header="Event" />
      <Column field="description" header="Description" />
    </DataTable>
  </div>
</template>

<style scoped>
.warehouse-task-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.warehouse-task-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.warehouse-task-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.warehouse-task-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.warehouse-task-detail__actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin: 1rem 0;
}
.warehouse-task-detail__action-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  flex-wrap: wrap;
}
</style>
