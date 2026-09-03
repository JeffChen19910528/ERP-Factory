<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Timeline from 'primevue/timeline'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { shipmentsApi } from '../api'
import type { ShipmentDto } from '../types'

/**
 * Combines Shipment Detail, Shipment Timeline, Shipment Status, Picking Screen, Packing Screen,
 * Carrier Selection, Tracking Number, and Delivery Confirmation into one page - each is either a
 * single action button (Generate Pick List/Confirm Picking/Confirm Packing) or a small dialog
 * (Ship Order captures Carrier/Tracking/Cost/Dates in one form; Confirm Delivery captures the actual
 * delivery date/note), mirroring how the Inventory Reservation Detail page folds its own six
 * conceptual pages into one.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const shipment = ref<ShipmentDto | null>(null)
const busy = ref(false)

const showShipDialog = ref(false)
const shipForm = ref({ carrierName: '', carrierService: '', trackingNumber: '', shippingCost: null as number | null, shipDate: new Date(), estimatedDeliveryDate: null as Date | null })

const showDeliveryDialog = ref(false)
const deliveryForm = ref({ actualDeliveryDate: new Date(), deliveryNote: '' })

const showCancelDialog = ref(false)
const cancelReason = ref('')

async function load() {
  shipment.value = await shipmentsApi.getById(id)
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function generatePickList() {
  busy.value = true
  try {
    await shipmentsApi.generatePickList(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function confirmPicking() {
  busy.value = true
  try {
    await shipmentsApi.confirmPicking(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function confirmPacking() {
  busy.value = true
  try {
    await shipmentsApi.confirmPacking(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function ship() {
  busy.value = true
  try {
    await shipmentsApi.ship(id, {
      carrierName: shipForm.value.carrierName,
      carrierService: shipForm.value.carrierService || null,
      trackingNumber: shipForm.value.trackingNumber,
      shippingCost: shipForm.value.shippingCost,
      shipDate: toIsoDate(shipForm.value.shipDate),
      estimatedDeliveryDate: shipForm.value.estimatedDeliveryDate ? toIsoDate(shipForm.value.estimatedDeliveryDate) : null
    })
    showShipDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function confirmDelivery() {
  busy.value = true
  try {
    await shipmentsApi.confirmDelivery(id, {
      actualDeliveryDate: toIsoDate(deliveryForm.value.actualDeliveryDate),
      deliveryNote: deliveryForm.value.deliveryNote || null
    })
    showDeliveryDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await shipmentsApi.cancel(id, cancelReason.value || undefined)
    showCancelDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="shipment" class="shipment-detail">
    <div class="shipment-detail__header">
      <h1>{{ shipment.code }}</h1>
      <Tag :value="shipment.status" />
      <span v-if="shipment.trackingNumber" class="shipment-detail__meta">{{ t('shipment.trackingNumber') }}: {{ shipment.trackingNumber }}</span>
    </div>

    <dl class="shipment-detail__meta-grid">
      <dt>{{ t('shipment.warehouse') }}</dt>
      <dd>{{ shipment.warehouseId }}</dd>
      <dt v-if="shipment.carrierName">{{ t('shipment.carrier') }}</dt>
      <dd v-if="shipment.carrierName">{{ shipment.carrierName }} {{ shipment.carrierService }}</dd>
      <dt v-if="shipment.shippingCost != null">{{ t('shipment.shippingCost') }}</dt>
      <dd v-if="shipment.shippingCost != null">{{ shipment.shippingCost }}</dd>
      <dt v-if="shipment.shipDate">{{ t('shipment.shipDate') }}</dt>
      <dd v-if="shipment.shipDate">{{ shipment.shipDate }}</dd>
      <dt v-if="shipment.estimatedDeliveryDate">{{ t('shipment.estimatedDeliveryDate') }}</dt>
      <dd v-if="shipment.estimatedDeliveryDate">{{ shipment.estimatedDeliveryDate }}</dd>
      <dt v-if="shipment.actualDeliveryDate">{{ t('shipment.actualDeliveryDate') }}</dt>
      <dd v-if="shipment.actualDeliveryDate">{{ shipment.actualDeliveryDate }}</dd>
    </dl>

    <div class="shipment-detail__actions">
      <Button
        v-if="shipment.status === 'Draft' && auth.hasPermission('Sales.Shipment.Update')"
        :label="t('shipment.generatePickList')"
        :loading="busy"
        @click="generatePickList"
      />
      <Button
        v-if="shipment.status === 'Picking' && auth.hasPermission('Sales.Shipment.Confirm')"
        :label="t('shipment.confirmPicking')"
        :loading="busy"
        @click="confirmPicking"
      />
      <Button
        v-if="shipment.status === 'Packing' && auth.hasPermission('Sales.Shipment.Confirm')"
        :label="t('shipment.confirmPacking')"
        :loading="busy"
        @click="confirmPacking"
      />
      <Button
        v-if="shipment.status === 'ReadyToShip' && auth.hasPermission('Sales.Shipment.Confirm')"
        :label="t('shipment.shipOrder')"
        :loading="busy"
        @click="showShipDialog = true"
      />
      <Button
        v-if="shipment.status === 'Shipped' && auth.hasPermission('Sales.Shipment.Deliver')"
        :label="t('shipment.confirmDelivery')"
        :loading="busy"
        @click="showDeliveryDialog = true"
      />
      <Button
        v-if="!['Shipped', 'Delivered', 'Cancelled'].includes(shipment.status) && auth.hasPermission('Sales.Shipment.Cancel')"
        :label="t('shipment.cancel')"
        severity="danger"
        text
        :loading="busy"
        @click="showCancelDialog = true"
      />
    </div>

    <h2>{{ t('shipment.lines') }}</h2>
    <DataTable :value="shipment.lines" dataKey="id">
      <Column field="productId" :header="t('shipment.product')" />
      <Column field="quantity" :header="t('shipment.quantity')" />
    </DataTable>

    <h2>{{ t('shipment.history') }}</h2>
    <Timeline :value="shipment.history" layout="vertical">
      <template #content="{ item }">
        <strong>{{ item.action }}</strong>
        <div v-if="item.reason">{{ item.reason }}</div>
        <small>{{ new Date(item.occurredAt).toLocaleString() }} - {{ item.status }}</small>
      </template>
    </Timeline>

    <Dialog v-model:visible="showShipDialog" :header="t('shipment.shipOrder')" modal>
      <div class="shipment-detail__dialog-field">
        <InputText v-model="shipForm.carrierName" :placeholder="t('shipment.carrier')" />
        <InputText v-model="shipForm.carrierService" :placeholder="t('shipment.carrierService')" />
        <InputText v-model="shipForm.trackingNumber" :placeholder="t('shipment.trackingNumber')" />
        <InputNumber v-model="shipForm.shippingCost" :placeholder="t('shipment.shippingCost')" :minFractionDigits="2" />
        <DatePicker v-model="shipForm.shipDate" :placeholder="t('shipment.shipDate')" />
        <DatePicker v-model="shipForm.estimatedDeliveryDate" :placeholder="t('shipment.estimatedDeliveryDate')" />
      </div>
      <template #footer>
        <Button :label="t('shipment.shipOrder')" @click="ship" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showDeliveryDialog" :header="t('shipment.confirmDelivery')" modal>
      <div class="shipment-detail__dialog-field">
        <DatePicker v-model="deliveryForm.actualDeliveryDate" :placeholder="t('shipment.actualDeliveryDate')" />
        <InputText v-model="deliveryForm.deliveryNote" :placeholder="t('shipment.deliveryNote')" />
      </div>
      <template #footer>
        <Button :label="t('shipment.confirmDelivery')" @click="confirmDelivery" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showCancelDialog" :header="t('shipment.cancel')" modal>
      <InputText v-model="cancelReason" :placeholder="t('shipment.reason')" />
      <template #footer>
        <Button :label="t('shipment.cancel')" severity="danger" @click="cancel" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.shipment-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.shipment-detail__meta {
  color: var(--p-text-muted-color, #666);
}
.shipment-detail__meta-grid {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.shipment-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.shipment-detail__dialog-field {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}
</style>
