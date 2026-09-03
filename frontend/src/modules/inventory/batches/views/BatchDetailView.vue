<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { batchesApi } from '../api'
import type { BatchAvailabilityDto, BatchDto, BatchReservationDto, InventoryTransactionDto } from '../types'

const route = useRoute()
const batch = ref<BatchDto | null>(null)
const availability = ref<BatchAvailabilityDto | null>(null)
const history = ref<InventoryTransactionDto[]>([])
const reservations = ref<BatchReservationDto[]>([])
const busy = ref(false)

const id = route.params.id as string

async function load() {
  const [batchResult, availabilityResult, historyResult, reservationsResult] = await Promise.all([
    batchesApi.getById(id),
    batchesApi.getAvailability(id),
    batchesApi.getHistory(id),
    batchesApi.getReservations(id)
  ])
  batch.value = batchResult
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

const quarantine = () => runAction(() => batchesApi.quarantine(id))
const release = () => runAction(() => batchesApi.release(id))
const recall = () => runAction(() => batchesApi.recall(id))
const expire = () => runAction(() => batchesApi.expire(id))
const close = () => runAction(() => batchesApi.close(id))

onMounted(load)
</script>

<template>
  <div v-if="batch" class="batch-detail">
    <div class="batch-detail__header">
      <h1>{{ batch.batchNumber }}</h1>
      <Tag :value="batch.status" />
    </div>

    <dl class="batch-detail__meta">
      <dt>Product</dt>
      <dd>{{ batch.productId }}</dd>
      <dt>Lot</dt>
      <dd>
        <router-link v-if="batch.lotId" :to="`/inventory/lots/${batch.lotId}`">{{ batch.lotId }}</router-link>
        <span v-else>-</span>
      </dd>
      <dt>Manufacturing Date</dt>
      <dd>{{ batch.manufacturingDate ?? '-' }}</dd>
      <dt>Expiration Date</dt>
      <dd>{{ batch.expirationDate ?? '-' }}</dd>
      <dt>Supplier Batch Number</dt>
      <dd>{{ batch.supplierBatchNumber ?? '-' }}</dd>
      <dt>Remark</dt>
      <dd>{{ batch.remark ?? '-' }}</dd>
    </dl>

    <div class="batch-detail__actions">
      <Button v-if="batch.status === 'Active'" label="Quarantine" severity="warn" :loading="busy" @click="quarantine" />
      <Button v-if="batch.status === 'Quarantined'" label="Release" severity="success" :loading="busy" @click="release" />
      <Button v-if="['Active', 'Quarantined'].includes(batch.status)" label="Recall" severity="danger" :loading="busy" @click="recall" />
      <Button v-if="['Active', 'Quarantined'].includes(batch.status)" label="Expire" severity="secondary" :loading="busy" @click="expire" />
      <Button v-if="['Recalled', 'Expired'].includes(batch.status)" label="Close" severity="secondary" text :loading="busy" @click="close" />
    </div>

    <h2>Availability</h2>
    <p class="batch-detail__hint">Read live from the Stock Ledger's own StockItem rows - never duplicated onto the Batch itself.</p>
    <dl v-if="availability" class="batch-detail__meta">
      <dt>Total On Hand</dt>
      <dd>{{ availability.totalOnHandQuantity }}</dd>
      <dt>Total Reserved</dt>
      <dd>{{ availability.totalReservedQuantity }}</dd>
      <dt>Total Available</dt>
      <dd>{{ availability.totalAvailableQuantity }}</dd>
    </dl>
    <DataTable :value="availability?.byWarehouse ?? []">
      <Column field="warehouseId" header="Warehouse" />
      <Column field="onHandQuantity" header="On Hand" />
      <Column field="reservedQuantity" header="Reserved" />
      <Column field="availableQuantity" header="Available" />
    </DataTable>

    <h2>History</h2>
    <p class="batch-detail__hint">Every Inventory Transaction posted under this Batch, across Goods Receipt, Purchase Return, Cycle Count, Stock Adjustment, and Stock Transfer.</p>
    <DataTable :value="history">
      <Column field="transactionDate" header="Date" />
      <Column field="transactionType" header="Type" />
      <Column field="direction" header="Direction" />
      <Column field="quantity" header="Quantity" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="referenceType" header="Source" />
    </DataTable>

    <h2>Reservations</h2>
    <p class="batch-detail__hint">Existing reservation allocations currently holding this Batch - a read-only view; reservation mechanics are unchanged.</p>
    <DataTable :value="reservations">
      <Column field="sourceModule" header="Source Module" />
      <Column field="sourceEntityId" header="Source Entity" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="quantity" header="Quantity" />
      <Column field="remainingToFulfill" header="Remaining to Fulfill" />
      <Column field="isReleased" header="Released" />
    </DataTable>
  </div>
</template>

<style scoped>
.batch-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.batch-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.batch-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.batch-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
