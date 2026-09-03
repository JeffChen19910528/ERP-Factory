<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { wavesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import {
  WAVE_PRIORITIES,
  type WaveConsolidatedLineDto,
  type WaveDto,
  type WaveHistoryEntryDto,
  type WavePriority,
  type WaveRouteLineDto,
  type WaveZoneGroupDto
} from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const wave = ref<WaveDto | null>(null)
const consolidatedLines = ref<WaveConsolidatedLineDto[]>([])
const zoneGroups = ref<WaveZoneGroupDto[]>([])
const routeLines = ref<WaveRouteLineDto[]>([])
const history = ref<WaveHistoryEntryDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const priority = ref<WavePriority>('Medium')

async function load() {
  const [waveResult, consolidatedResult, zoneResult, routeResult, historyResult] = await Promise.all([
    wavesApi.getById(id),
    wavesApi.getConsolidatedLines(id),
    wavesApi.getZonePickView(id),
    wavesApi.getRoute(id),
    wavesApi.getHistory(id)
  ])
  wave.value = waveResult
  consolidatedLines.value = consolidatedResult
  zoneGroups.value = zoneResult
  routeLines.value = routeResult
  history.value = historyResult
  priority.value = waveResult.priority
}

async function runAction(action: () => Promise<void>) {
  busy.value = true
  errorMessage.value = null
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Wave may have changed since it was loaded.'
  } finally {
    busy.value = false
  }
}

const changePriority = () => runAction(() => wavesApi.changePriority(id, { priority: priority.value }))
const release = () => runAction(() => wavesApi.release(id))
const cancel = () => runAction(() => wavesApi.cancel(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Cancelled':
      return 'danger'
    case 'Released':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="wave" class="wave-detail">
    <div class="wave-detail__header">
      <h1>Wave</h1>
      <Tag :value="wave.status" :severity="statusSeverity(wave.status)" />
    </div>

    <p v-if="errorMessage" class="wave-detail__error">{{ errorMessage }}</p>

    <dl class="wave-detail__meta">
      <dt>Warehouse</dt>
      <dd>{{ wave.warehouseId }}</dd>
      <dt>Priority</dt>
      <dd>{{ wave.priority }}</dd>
      <dt>Remark</dt>
      <dd>{{ wave.remark ?? '-' }}</dd>
    </dl>

    <div v-if="!['Completed', 'Cancelled'].includes(wave.status)" class="wave-detail__actions">
      <div v-if="auth.hasPermission('WarehouseManagement.Wave.ChangePriority')" class="wave-detail__action-row">
        <Select v-model="priority" :options="WAVE_PRIORITIES" />
        <Button label="Change Priority" text :loading="busy" @click="changePriority" />
      </div>

      <div class="wave-detail__action-row">
        <Button
          v-if="wave.status === 'Draft' && auth.hasPermission('WarehouseManagement.Wave.Release')"
          label="Release"
          severity="success"
          :loading="busy"
          @click="release"
        />
        <Button
          v-if="['Draft', 'Released'].includes(wave.status) && auth.hasPermission('WarehouseManagement.Wave.Cancel')"
          label="Cancel Wave"
          severity="danger"
          text
          :loading="busy"
          @click="cancel"
        />
      </div>
    </div>

    <h2>Pick Lists</h2>
    <p class="wave-detail__hint">
      Every Pick List member of this Wave. Release/Cancel here has zero side effect on any of these - Picking
      remains entirely responsible for their own execution lifecycle.
    </p>
    <DataTable :value="wave.lines" dataKey="id">
      <Column header="Pick List">
        <template #body="{ data }">
          <router-link :to="`/warehouse-management/pick-lists/${data.pickListId}`">{{ data.pickListId }}</router-link>
        </template>
      </Column>
      <Column field="shipmentId" header="Shipment" />
    </DataTable>

    <h2>Consolidated Pick View</h2>
    <p class="wave-detail__hint">
      Computed at query time from every member Pick List's own Lines, grouped by Product and Suggested Bin -
      pick this Product from this Bin once, satisfying every contributing Shipment. Never a persisted copy.
    </p>
    <DataTable :value="consolidatedLines" dataKey="productId">
      <Column field="productId" header="Product" />
      <Column field="suggestedBinId" header="Suggested Bin">
        <template #body="{ data }">{{ data.suggestedBinId ?? '-' }}</template>
      </Column>
      <Column field="totalRequestedQuantity" header="Total Requested Quantity" />
      <Column header="Contributing Shipments">
        <template #body="{ data }">{{ data.contributingShipmentIds.join(', ') || '-' }}</template>
      </Column>
    </DataTable>

    <h2>Zone Picking</h2>
    <p class="wave-detail__hint">
      The same Consolidated Pick view rows, grouped by the resolved Bin's own Zone - so this Wave's picking
      work can be split across multiple Warehouse Staff, each assigned one Zone, working in parallel. Rows
      with no resolved Bin (Manual strategy) appear under "Unassigned".
    </p>
    <div v-for="group in zoneGroups" :key="group.zone" class="wave-detail__zone-group">
      <h3>Zone: {{ group.zone }}</h3>
      <DataTable :value="group.lines" dataKey="productId">
        <Column field="productId" header="Product" />
        <Column field="suggestedBinId" header="Suggested Bin">
          <template #body="{ data }">{{ data.suggestedBinId ?? '-' }}</template>
        </Column>
        <Column field="totalRequestedQuantity" header="Total Requested Quantity" />
        <Column header="Contributing Shipments">
          <template #body="{ data }">{{ data.contributingShipmentIds.join(', ') || '-' }}</template>
        </Column>
      </DataTable>
    </div>

    <h2>Route</h2>
    <p class="wave-detail__hint">
      A suggested pick sequence ordering the same Consolidated Pick view rows by each resolved Bin's own
      Zone/Aisle/Rack/Shelf location path - a documented proxy for travel-distance optimization, not a real
      shortest-path computation. Rows with no resolved Bin (Manual strategy) sort last.
    </p>
    <DataTable :value="routeLines" dataKey="binCode">
      <Column header="#">
        <template #body="{ index }">{{ index + 1 }}</template>
      </Column>
      <Column header="Bin Code">
        <template #body="{ data }">{{ data.binCode ?? '-' }}</template>
      </Column>
      <Column header="Product">
        <template #body="{ data }">{{ data.line.productId }}</template>
      </Column>
      <Column header="Total Requested Quantity">
        <template #body="{ data }">{{ data.line.totalRequestedQuantity }}</template>
      </Column>
      <Column header="Contributing Shipments">
        <template #body="{ data }">{{ data.line.contributingShipmentIds.join(', ') || '-' }}</template>
      </Column>
    </DataTable>

    <h2>History</h2>
    <p class="wave-detail__hint">Every transition this Wave has gone through, in order.</p>
    <DataTable :value="history">
      <Column field="occurredAt" header="Occurred At" />
      <Column field="eventType" header="Event" />
      <Column field="detail" header="Detail" />
    </DataTable>
  </div>
</template>

<style scoped>
.wave-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.wave-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.wave-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.wave-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.wave-detail__actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin: 1rem 0;
}
.wave-detail__action-row {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  flex-wrap: wrap;
}
.wave-detail__zone-group {
  margin-bottom: 1rem;
}
</style>
