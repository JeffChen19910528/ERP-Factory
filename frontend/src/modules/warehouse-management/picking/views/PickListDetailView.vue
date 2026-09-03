<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import { pickListsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { PickListDto } from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const pickList = ref<PickListDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

interface LineFormState {
  scannedBinCode: string
  scannedProductId: string
  quantity: number | null
  lotNumber: string
  batchNumber: string
  serialNumbers: string
  shortPickReason: string
  exceptionReason: string
}

const lineForms = reactive<Record<string, LineFormState>>({})

function lineForm(lineId: string): LineFormState {
  if (!lineForms[lineId]) {
    lineForms[lineId] = {
      scannedBinCode: '',
      scannedProductId: '',
      quantity: null,
      lotNumber: '',
      batchNumber: '',
      serialNumbers: '',
      shortPickReason: '',
      exceptionReason: ''
    }
  }
  return lineForms[lineId]
}

async function load() {
  pickList.value = await pickListsApi.getById(id)
}

async function runAction(action: () => Promise<void>) {
  busy.value = true
  errorMessage.value = null
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Pick List may have changed since it was loaded.'
  } finally {
    busy.value = false
  }
}

function confirmLine(lineId: string) {
  const form = lineForm(lineId)
  return runAction(() =>
    pickListsApi.confirmLine(id, lineId, {
      scannedBinCode: form.scannedBinCode || null,
      scannedProductId: form.scannedProductId || null,
      quantity: form.quantity ?? null,
      lotNumber: form.lotNumber || null,
      batchNumber: form.batchNumber || null,
      serialNumbers: form.serialNumbers || null
    })
  )
}

function shortPickLine(lineId: string) {
  const form = lineForm(lineId)
  return runAction(() => pickListsApi.shortPickLine(id, lineId, { shortPickReason: form.shortPickReason }))
}

function reportException(lineId: string) {
  const form = lineForm(lineId)
  return runAction(() => pickListsApi.reportException(id, lineId, { exceptionReason: form.exceptionReason }))
}

function resolveException(lineId: string) {
  return runAction(() => pickListsApi.resolveException(id, lineId))
}

const complete = () => runAction(() => pickListsApi.complete(id))
const cancel = () => runAction(() => pickListsApi.cancel(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
    case 'Picked':
      return 'success'
    case 'Exception':
    case 'Cancelled':
      return 'danger'
    case 'ShortPicked':
      return 'warn'
    case 'InProgress':
      return 'info'
    default:
      return 'secondary'
  }
}

function isLineActionable(lineStatus: string): boolean {
  return lineStatus === 'Pending' || lineStatus === 'InProgress'
}

onMounted(load)
</script>

<template>
  <div v-if="pickList" class="pick-list-detail">
    <div class="pick-list-detail__header">
      <h1>Pick List</h1>
      <Tag :value="pickList.status" :severity="statusSeverity(pickList.status)" />
    </div>

    <p v-if="errorMessage" class="pick-list-detail__error">{{ errorMessage }}</p>

    <dl class="pick-list-detail__meta">
      <dt>Shipment</dt>
      <dd>{{ pickList.shipmentId }}</dd>
      <dt>Warehouse</dt>
      <dd>{{ pickList.warehouseId }}</dd>
      <dt>Strategy</dt>
      <dd>{{ pickList.pickingStrategy }}</dd>
      <dt>Remark</dt>
      <dd>{{ pickList.remark ?? '-' }}</dd>
    </dl>

    <div class="pick-list-detail__header-actions">
      <Button
        v-if="pickList.status === 'InProgress' && auth.hasPermission('WarehouseManagement.Picking.Complete')"
        label="Complete Pick List"
        severity="success"
        :loading="busy"
        @click="complete"
      />
      <Button
        v-if="pickList.status === 'Pending' && auth.hasPermission('WarehouseManagement.Picking.Cancel')"
        label="Cancel Pick List"
        severity="danger"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <DataTable :value="pickList.lines" dataKey="id">
      <Column field="productId" header="Product" />
      <Column header="Requested / Picked">
        <template #body="{ data }">{{ data.requestedQuantity }} / {{ data.pickedQuantity }}</template>
      </Column>
      <Column field="suggestedBinId" header="Suggested Bin">
        <template #body="{ data }">{{ data.suggestedBinId ?? '-' }}</template>
      </Column>
      <Column header="Directed">
        <template #body="{ data }">{{ data.isDirected ? 'Yes' : 'No' }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.lineStatus" :severity="statusSeverity(data.lineStatus)" />
        </template>
      </Column>
      <Column field="confirmedBinId" header="Confirmed Bin">
        <template #body="{ data }">{{ data.confirmedBinId ?? '-' }}</template>
      </Column>
      <Column header="Confirmed Lot / Batch / Serial">
        <template #body="{ data }">
          {{ data.confirmedLotNumber ?? '-' }} / {{ data.confirmedBatchNumber ?? '-' }} / {{ data.confirmedSerialNumbers ?? '-' }}
        </template>
      </Column>
      <Column header="Short Pick / Exception Reason">
        <template #body="{ data }">{{ data.shortPickReason ?? data.exceptionReason ?? '-' }}</template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="pick-list-detail__line-actions">
            <div
              v-if="isLineActionable(data.lineStatus) && auth.hasPermission('WarehouseManagement.Picking.Confirm')"
              class="pick-list-detail__action-row"
            >
              <InputText v-model="lineForm(data.id).scannedBinCode" placeholder="Bin Code" size="small" />
              <InputText v-model="lineForm(data.id).scannedProductId" placeholder="Product Id" size="small" />
              <InputNumber v-model="lineForm(data.id).quantity" placeholder="Qty" size="small" />
              <InputText v-model="lineForm(data.id).lotNumber" placeholder="Lot" size="small" />
              <InputText v-model="lineForm(data.id).batchNumber" placeholder="Batch" size="small" />
              <InputText v-model="lineForm(data.id).serialNumbers" placeholder="Serial(s)" size="small" />
              <Button label="Confirm" size="small" :loading="busy" @click="confirmLine(data.id)" />
            </div>

            <div
              v-if="isLineActionable(data.lineStatus) && auth.hasPermission('WarehouseManagement.Picking.ShortPick')"
              class="pick-list-detail__action-row"
            >
              <InputText v-model="lineForm(data.id).shortPickReason" placeholder="Short Pick Reason" size="small" />
              <Button label="Short Pick" size="small" severity="warn" :loading="busy" @click="shortPickLine(data.id)" />
            </div>

            <div
              v-if="data.lineStatus === 'Exception'"
              class="pick-list-detail__action-row"
            >
              <Button
                v-if="auth.hasPermission('WarehouseManagement.Picking.ShortPick')"
                label="Short Pick"
                size="small"
                severity="warn"
                :loading="busy"
                @click="shortPickLine(data.id)"
              />
              <template v-if="auth.hasPermission('WarehouseManagement.Picking.ShortPick')">
                <InputText v-model="lineForm(data.id).shortPickReason" placeholder="Short Pick Reason" size="small" />
              </template>
              <Button
                v-if="auth.hasPermission('WarehouseManagement.Picking.ResolveException')"
                label="Resolve Exception"
                size="small"
                text
                :loading="busy"
                @click="resolveException(data.id)"
              />
            </div>

            <div
              v-if="isLineActionable(data.lineStatus) && auth.hasPermission('WarehouseManagement.Picking.ReportException')"
              class="pick-list-detail__action-row"
            >
              <InputText v-model="lineForm(data.id).exceptionReason" placeholder="Exception Reason" size="small" />
              <Button label="Report Exception" size="small" severity="danger" text :loading="busy" @click="reportException(data.id)" />
            </div>
          </div>
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.pick-list-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.pick-list-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.pick-list-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.pick-list-detail__header-actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.pick-list-detail__line-actions {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
  min-width: 22rem;
}
.pick-list-detail__action-row {
  display: flex;
  gap: 0.4rem;
  align-items: center;
  flex-wrap: wrap;
}
</style>
