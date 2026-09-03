<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import { crossDockTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { CrossDockHistoryEntryDto, CrossDockTaskDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const task = ref<CrossDockTaskDto | null>(null)
const history = ref<CrossDockHistoryEntryDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const scannedSourceBinCode = ref('')
const scannedDestinationBinCode = ref('')
const confirmProductId = ref('')
const confirmLotNumber = ref('')
const confirmBatchNumber = ref('')
const confirmSerialNumbers = ref('')

async function load() {
  const [taskResult, historyResult] = await Promise.all([crossDockTasksApi.getById(id), crossDockTasksApi.getHistory(id)])
  task.value = taskResult
  history.value = historyResult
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

const confirmSourceBin = () =>
  runAction(() => crossDockTasksApi.confirmSourceBin(id, { scannedBinCode: scannedSourceBinCode.value }))
const confirmItem = () =>
  runAction(() =>
    crossDockTasksApi.confirmItem(id, {
      productId: confirmProductId.value,
      lotNumber: confirmLotNumber.value || null,
      batchNumber: confirmBatchNumber.value || null,
      serialNumbers: confirmSerialNumbers.value || null
    })
  )
const confirmDestinationBin = () =>
  runAction(() => crossDockTasksApi.confirmDestinationBin(id, { scannedBinCode: scannedDestinationBinCode.value }))
const resolveException = () => runAction(() => crossDockTasksApi.resolveException(id))
const complete = () => runAction(() => crossDockTasksApi.complete(id))
const cancel = () => runAction(() => crossDockTasksApi.cancel(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Exception':
      return 'danger'
    case 'Cancelled':
      return 'danger'
    case 'Confirmed':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="task" class="cross-dock-detail">
    <div class="cross-dock-detail__header">
      <h1>Cross Dock Task</h1>
      <Tag :value="task.status" :severity="statusSeverity(task.status)" />
    </div>

    <p v-if="errorMessage" class="cross-dock-detail__error">{{ errorMessage }}</p>

    <dl class="cross-dock-detail__meta">
      <dt>Warehouse Task</dt>
      <dd>{{ task.warehouseTaskId }}</dd>
      <dt>Source Bin</dt>
      <dd>{{ task.sourceBinId }} ({{ task.isSourceBinConfirmed ? 'Confirmed' : 'Not confirmed' }})</dd>
      <dt>Destination Bin</dt>
      <dd>{{ task.destinationBinId }} ({{ task.isDestinationBinConfirmed ? 'Confirmed' : 'Not confirmed' }})</dd>
      <dt>Item Confirmed</dt>
      <dd>{{ task.isItemConfirmed ? 'Yes' : 'No' }}</dd>
      <dt>Confirmed Lot / Batch / Serial</dt>
      <dd>{{ task.confirmedLotNumber ?? '-' }} / {{ task.confirmedBatchNumber ?? '-' }} / {{ task.confirmedSerialNumbers ?? '-' }}</dd>
      <dt>Exception</dt>
      <dd>{{ task.exceptionReason ?? '-' }}</dd>
      <dt>Source Document</dt>
      <dd>{{ task.sourceReferenceType ? `${task.sourceReferenceType} (${task.sourceReferenceId})` : '-' }}</dd>
      <dt>Demand Document</dt>
      <dd>{{ task.demandReferenceType ? `${task.demandReferenceType} (${task.demandReferenceId})` : '-' }}</dd>
      <dt>Remark</dt>
      <dd>{{ task.remark ?? '-' }}</dd>
    </dl>

    <div v-if="!['Completed', 'Cancelled'].includes(task.status)" class="cross-dock-detail__actions">
      <div
        v-if="task.status === 'Identified' && auth.hasPermission('WarehouseManagement.CrossDock.ConfirmSourceBin')"
        class="cross-dock-detail__action-row"
      >
        <InputText v-model="scannedSourceBinCode" placeholder="Scanned Source Bin Code" />
        <Button label="Confirm Source Bin" :loading="busy" @click="confirmSourceBin" />
      </div>

      <div
        v-if="task.status === 'Identified' && auth.hasPermission('WarehouseManagement.CrossDock.ConfirmItem')"
        class="cross-dock-detail__action-row"
      >
        <InputText v-model="confirmProductId" placeholder="Product Id" />
        <InputText v-model="confirmLotNumber" placeholder="Lot" />
        <InputText v-model="confirmBatchNumber" placeholder="Batch" />
        <InputText v-model="confirmSerialNumbers" placeholder="Serial(s)" />
        <Button label="Confirm Item" :loading="busy" @click="confirmItem" />
      </div>

      <div
        v-if="task.status === 'Identified' && auth.hasPermission('WarehouseManagement.CrossDock.ConfirmDestinationBin')"
        class="cross-dock-detail__action-row"
      >
        <InputText v-model="scannedDestinationBinCode" placeholder="Scanned Destination Bin Code" />
        <Button label="Confirm Destination Bin" :loading="busy" @click="confirmDestinationBin" />
      </div>

      <div
        v-if="task.status === 'Exception' && auth.hasPermission('WarehouseManagement.CrossDock.ResolveException')"
        class="cross-dock-detail__action-row"
      >
        <Button label="Resolve Exception" text :loading="busy" @click="resolveException" />
      </div>

      <div class="cross-dock-detail__action-row">
        <Button
          v-if="task.status === 'Confirmed' && auth.hasPermission('WarehouseManagement.CrossDock.Complete')"
          label="Complete Cross Dock"
          severity="success"
          :loading="busy"
          @click="complete"
        />
        <Button
          v-if="auth.hasPermission('WarehouseManagement.CrossDock.Cancel')"
          label="Cancel Task"
          severity="danger"
          text
          :loading="busy"
          @click="cancel"
        />
      </div>
    </div>

    <h2>History</h2>
    <p class="cross-dock-detail__hint">Every transition this Task has gone through, in order.</p>
    <DataTable :value="history">
      <Column field="occurredAt" header="Occurred At" />
      <Column field="eventType" header="Event" />
      <Column field="detail" header="Detail" />
    </DataTable>
  </div>
</template>

<style scoped>
.cross-dock-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.cross-dock-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.cross-dock-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.cross-dock-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.cross-dock-detail__actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin: 1rem 0;
}
.cross-dock-detail__action-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  flex-wrap: wrap;
}
</style>
