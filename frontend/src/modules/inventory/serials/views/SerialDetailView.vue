<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { serialsApi } from '../api'
import type { InventoryTransactionDto, SerialAvailabilityDto, SerialDto, SerialReservationDto } from '../types'

const route = useRoute()
const serial = ref<SerialDto | null>(null)
const availability = ref<SerialAvailabilityDto | null>(null)
const history = ref<InventoryTransactionDto[]>([])
const reservations = ref<SerialReservationDto[]>([])
const busy = ref(false)

const id = route.params.id as string

async function load() {
  const [serialResult, availabilityResult, historyResult, reservationsResult] = await Promise.all([
    serialsApi.getById(id),
    serialsApi.getAvailability(id),
    serialsApi.getHistory(id),
    serialsApi.getReservations(id)
  ])
  serial.value = serialResult
  availability.value = availabilityResult
  history.value = historyResult
  reservations.value = reservationsResult
}

async function runAction(action: () => Promise<void>) {
  busy.value = true
  try {
    await action()
    await load()
  } finally {
    busy.value = false
  }
}

const quarantine = () => runAction(() => serialsApi.quarantine(id))
const release = () => runAction(() => serialsApi.release(id))
const recall = () => runAction(() => serialsApi.recall(id))
const expire = () => runAction(() => serialsApi.expire(id))
const close = () => runAction(() => serialsApi.close(id))

onMounted(load)
</script>

<template>
  <div v-if="serial" class="serial-detail">
    <div class="serial-detail__header">
      <h1>{{ serial.serialNumber }}</h1>
      <Tag :value="serial.status" />
    </div>

    <dl class="serial-detail__meta">
      <dt>Product</dt>
      <dd>{{ serial.productId }}</dd>
      <dt>Lot</dt>
      <dd>
        <router-link v-if="serial.lotId" :to="`/inventory/lots/${serial.lotId}`">{{ serial.lotId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Batch</dt>
      <dd>
        <router-link v-if="serial.batchId" :to="`/inventory/batches/${serial.batchId}`">{{ serial.batchId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Remark</dt>
      <dd>{{ serial.remark ?? '-' }}</dd>
    </dl>

    <div class="serial-detail__actions">
      <Button v-if="serial.status === 'Active'" label="Quarantine" severity="warn" :loading="busy" @click="quarantine" />
      <Button v-if="serial.status === 'Quarantined'" label="Release" severity="success" :loading="busy" @click="release" />
      <Button v-if="['Active', 'Quarantined'].includes(serial.status)" label="Recall" severity="danger" :loading="busy" @click="recall" />
      <Button v-if="['Active', 'Quarantined'].includes(serial.status)" label="Expire" severity="secondary" :loading="busy" @click="expire" />
      <Button v-if="['Recalled', 'Expired'].includes(serial.status)" label="Close" severity="secondary" text :loading="busy" @click="close" />
    </div>

    <h2>Availability</h2>
    <p class="serial-detail__hint">Derived from Inventory Transaction history (net In minus Out quantity) - a single unit has no per-serial Stock Ledger row.</p>
    <dl v-if="availability" class="serial-detail__meta">
      <dt>On Hand</dt>
      <dd>{{ availability.isOnHand ? 'Yes' : 'No' }}</dd>
      <dt>Net Quantity</dt>
      <dd>{{ availability.netQuantity }}</dd>
      <dt>Reserved</dt>
      <dd>{{ availability.isReserved ? 'Yes' : 'No' }}</dd>
    </dl>

    <h2>History</h2>
    <p class="serial-detail__hint">Every Inventory Transaction whose own Serial Numbers include this unit, across Goods Receipt, Purchase Return, Cycle Count, Stock Adjustment, and Stock Transfer.</p>
    <DataTable :value="history">
      <Column field="transactionDate" header="Date" />
      <Column field="transactionType" header="Type" />
      <Column field="direction" header="Direction" />
      <Column field="quantity" header="Quantity" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="referenceType" header="Source" />
    </DataTable>

    <h2>Reservations</h2>
    <p class="serial-detail__hint">Existing reservation allocations currently holding this unit - a read-only view; reservation mechanics are unchanged.</p>
    <DataTable :value="reservations">
      <Column field="sourceModule" header="Source Module" />
      <Column field="sourceEntityId" header="Source Entity" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="isReleased" header="Released" />
    </DataTable>
  </div>
</template>

<style scoped>
.serial-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.serial-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.serial-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.serial-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
