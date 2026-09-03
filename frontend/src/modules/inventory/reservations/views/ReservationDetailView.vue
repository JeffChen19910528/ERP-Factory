<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Timeline from 'primevue/timeline'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { reservationsApi } from '../api'
import type { InventoryReservationDto, ReservationAllocationDto } from '../types'

/**
 * Combines Reservation Detail, Reservation Status, Warehouse Allocation View, Lot/Batch Selection and
 * Reservation Timeline into one page - the backend exposes them as separate read endpoints
 * (GetReservationDetail/Status/History) but the Allocations table already carries Warehouse/Lot/Batch/
 * Serial columns, so a single detail page covers all of them without duplicating navigation.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const reservation = ref<InventoryReservationDto | null>(null)
const busy = ref(false)

const showReleaseDialog = ref(false)
const releaseReason = ref('')
const showCancelDialog = ref(false)
const cancelReason = ref('')
const showRollbackDialog = ref(false)
const rollbackReason = ref('')
const rollbackTarget = ref<ReservationAllocationDto | null>(null)

async function load() {
  reservation.value = await reservationsApi.getById(id)
}

async function release() {
  busy.value = true
  try {
    await reservationsApi.release(id, releaseReason.value || undefined)
    showReleaseDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await reservationsApi.cancel(id, cancelReason.value || undefined)
    showCancelDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

function openRollback(allocation: ReservationAllocationDto) {
  rollbackTarget.value = allocation
  rollbackReason.value = ''
  showRollbackDialog.value = true
}

async function rollback() {
  if (!rollbackTarget.value) return
  busy.value = true
  try {
    await reservationsApi.rollbackAllocation(id, rollbackTarget.value.id, rollbackReason.value)
    showRollbackDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

const isActive = () => reservation.value != null && !['Released', 'Cancelled', 'Expired'].includes(reservation.value.status)

onMounted(load)
</script>

<template>
  <div v-if="reservation" class="reservation-detail">
    <div class="reservation-detail__header">
      <h1>{{ reservation.sourceModule }} / {{ reservation.sourceEntityId }}</h1>
      <Tag :value="reservation.status" />
      <span class="reservation-detail__meta">{{ t('reservation.priority') }}: {{ reservation.priority }}</span>
      <span v-if="reservation.expiresAt" class="reservation-detail__meta">
        {{ t('reservation.expiresAt') }}: {{ new Date(reservation.expiresAt).toLocaleString() }}
      </span>
    </div>

    <div class="reservation-detail__actions">
      <Button
        v-if="isActive() && auth.hasPermission('Sales.Inventory.Release')"
        :label="t('reservation.release')"
        severity="secondary"
        :loading="busy"
        @click="showReleaseDialog = true"
      />
      <Button
        v-if="isActive() && auth.hasPermission('Sales.Inventory.Release')"
        :label="t('reservation.cancel')"
        severity="danger"
        text
        :loading="busy"
        @click="showCancelDialog = true"
      />
    </div>

    <h2>{{ t('reservation.requestLines') }}</h2>
    <DataTable :value="reservation.requestLines" dataKey="id">
      <Column field="lineNumber" header="#" />
      <Column field="productId" :header="t('reservation.product')" />
      <Column field="requestedQuantity" :header="t('reservation.requestedQuantity')" />
      <Column field="allocatedQuantity" :header="t('reservation.allocatedQuantity')" />
      <Column field="remainingQuantity" :header="t('reservation.remainingQuantity')" />
    </DataTable>

    <h2>{{ t('reservation.allocations') }}</h2>
    <DataTable :value="reservation.allocations" dataKey="id">
      <Column field="lineNumber" header="#" />
      <Column field="productId" :header="t('reservation.product')" />
      <Column field="warehouseId" :header="t('reservation.warehouse')" />
      <Column field="lotNumber" :header="t('reservation.lot')" />
      <Column field="batchNumber" :header="t('reservation.batch')" />
      <Column field="quantity" :header="t('reservation.quantity')" />
      <Column :header="t('reservation.serials')">
        <template #body="{ data }">{{ (data.serialNumbers as string[]).join(', ') }}</template>
      </Column>
      <Column field="isReleased" :header="t('reservation.released')">
        <template #body="{ data }">
          <Tag :value="data.isReleased ? 'Released' : 'Active'" :severity="data.isReleased ? 'secondary' : 'success'" />
        </template>
      </Column>
      <Column v-if="auth.hasPermission('Sales.Inventory.Override')" header="">
        <template #body="{ data }">
          <Button
            v-if="!data.isReleased"
            :label="t('reservation.rollback')"
            text
            size="small"
            @click="openRollback(data)"
          />
        </template>
      </Column>
    </DataTable>

    <h2>{{ t('reservation.history') }}</h2>
    <Timeline :value="reservation.history" layout="vertical">
      <template #content="{ item }">
        <strong>{{ item.action }}</strong>
        <div v-if="item.quantity">{{ t('reservation.quantity') }}: {{ item.quantity }}</div>
        <div v-if="item.reason">{{ item.reason }}</div>
        <small>{{ new Date(item.occurredAt).toLocaleString() }}</small>
      </template>
    </Timeline>

    <Dialog v-model:visible="showReleaseDialog" :header="t('reservation.release')" modal>
      <InputText v-model="releaseReason" :placeholder="t('reservation.reason')" />
      <template #footer>
        <Button :label="t('reservation.release')" severity="secondary" @click="release" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showCancelDialog" :header="t('reservation.cancel')" modal>
      <InputText v-model="cancelReason" :placeholder="t('reservation.reason')" />
      <template #footer>
        <Button :label="t('reservation.cancel')" severity="danger" @click="cancel" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRollbackDialog" :header="t('reservation.rollback')" modal>
      <InputText v-model="rollbackReason" :placeholder="t('reservation.reason')" />
      <template #footer>
        <Button :label="t('reservation.rollback')" severity="warning" @click="rollback" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.reservation-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.reservation-detail__meta {
  color: var(--p-text-muted-color, #666);
}
.reservation-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
</style>
