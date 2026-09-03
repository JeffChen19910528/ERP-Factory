<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { shipmentsApi } from '../api'
import type { CreateShipmentRequest, ShipmentLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  code: '',
  salesOrderId: '',
  warehouseId: '',
  remark: ''
})

const lines = ref<ShipmentLineInput[]>([{ salesOrderLineId: '', productId: '', quantity: 1 }])

function addLine() {
  lines.value.push({ salesOrderLineId: '', productId: '', quantity: 1 })
}

function removeLine(index: number) {
  lines.value.splice(index, 1)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateShipmentRequest = {
      code: form.code,
      salesOrderId: form.salesOrderId,
      warehouseId: form.warehouseId,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await shipmentsApi.create(request)
    router.push(`/sales/shipments/${id}`)
  } catch {
    errorMessage.value = 'Failed to create shipment. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="shipment-create">
    <h1>{{ t('shipment.newShipment') }}</h1>

    <div class="shipment-create__field">
      <label for="code">{{ t('shipment.code') }}</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="shipment-create__field">
      <label for="salesOrderId">{{ t('shipment.salesOrder') }} Id</label>
      <InputText id="salesOrderId" v-model="form.salesOrderId" />
    </div>
    <div class="shipment-create__field">
      <label for="warehouseId">{{ t('shipment.warehouse') }} Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="shipment-create__field">
      <label for="remark">{{ t('shipment.remark') }}</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>{{ t('shipment.lines') }}</h2>
    <div v-for="(line, index) in lines" :key="index" class="shipment-create__line">
      <InputText v-model="line.salesOrderLineId" placeholder="Sales Order Line Id" />
      <InputText v-model="line.productId" :placeholder="t('shipment.product') + ' Id'" />
      <InputNumber v-model="line.quantity" :placeholder="t('shipment.quantity')" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="shipment-create__error">{{ errorMessage }}</p>

    <div class="shipment-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.shipment-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.shipment-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.shipment-create__error {
  color: var(--p-red-500, #e24c4c);
}
.shipment-create__actions {
  margin-top: 1rem;
}
</style>
