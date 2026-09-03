<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import { putAwayTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { PutAwayTaskDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const task = ref<PutAwayTaskDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const scannedBinCode = ref('')
const confirmLotNumber = ref('')
const confirmBatchNumber = ref('')
const confirmSerialNumbers = ref('')

async function load() {
  task.value = await putAwayTasksApi.getById(id)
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

const confirmBin = () => runAction(() => putAwayTasksApi.confirmBin(id, { scannedBinCode: scannedBinCode.value }))
const confirmItem = () =>
  runAction(() =>
    putAwayTasksApi.confirmItem(id, {
      lotNumber: confirmLotNumber.value || null,
      batchNumber: confirmBatchNumber.value || null,
      serialNumbers: confirmSerialNumbers.value || null
    })
  )
const resolveException = () => runAction(() => putAwayTasksApi.resolveException(id))
const complete = () => runAction(() => putAwayTasksApi.complete(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Exception':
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
  <div v-if="task" class="put-away-detail">
    <div class="put-away-detail__header">
      <h1>Put-away Task</h1>
      <Tag :value="task.status" :severity="statusSeverity(task.status)" />
    </div>

    <p v-if="errorMessage" class="put-away-detail__error">{{ errorMessage }}</p>

    <dl class="put-away-detail__meta">
      <dt>Warehouse Task</dt>
      <dd>{{ task.warehouseTaskId }}</dd>
      <dt>Strategy</dt>
      <dd>{{ task.strategy }} ({{ task.isDirected ? 'Directed' : 'Manual' }})</dd>
      <dt>Suggested Bin</dt>
      <dd>{{ task.suggestedBinId }}</dd>
      <dt>Confirmed Bin</dt>
      <dd>{{ task.confirmedBinId ?? '-' }}</dd>
      <dt>Item Confirmed</dt>
      <dd>{{ task.isItemConfirmed ? 'Yes' : 'No' }}</dd>
      <dt>Confirmed Lot / Batch / Serial</dt>
      <dd>{{ task.confirmedLotNumber ?? '-' }} / {{ task.confirmedBatchNumber ?? '-' }} / {{ task.confirmedSerialNumbers ?? '-' }}</dd>
      <dt>Exception</dt>
      <dd>{{ task.exceptionReason ?? '-' }}</dd>
    </dl>

    <div v-if="task.status !== 'Completed'" class="put-away-detail__actions">
      <div v-if="task.status === 'Pending' && auth.hasPermission('WarehouseManagement.PutAway.ConfirmBin')" class="put-away-detail__action-row">
        <InputText v-model="scannedBinCode" placeholder="Scanned Bin Code" />
        <Button label="Confirm Bin" :loading="busy" @click="confirmBin" />
      </div>

      <div v-if="task.status === 'Pending' && auth.hasPermission('WarehouseManagement.PutAway.ConfirmItem')" class="put-away-detail__action-row">
        <InputText v-model="confirmLotNumber" placeholder="Lot" />
        <InputText v-model="confirmBatchNumber" placeholder="Batch" />
        <InputText v-model="confirmSerialNumbers" placeholder="Serial(s)" />
        <Button label="Confirm Item" :loading="busy" @click="confirmItem" />
      </div>

      <div v-if="task.status === 'Exception' && auth.hasPermission('WarehouseManagement.PutAway.ResolveException')" class="put-away-detail__action-row">
        <Button label="Resolve Exception" text :loading="busy" @click="resolveException" />
      </div>

      <div v-if="task.status === 'Confirmed' && auth.hasPermission('WarehouseManagement.PutAway.Complete')" class="put-away-detail__action-row">
        <Button label="Complete Put-away" severity="success" :loading="busy" @click="complete" />
      </div>
    </div>
  </div>
</template>

<style scoped>
.put-away-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.put-away-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.put-away-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.put-away-detail__actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin: 1rem 0;
}
.put-away-detail__action-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  flex-wrap: wrap;
}
</style>
