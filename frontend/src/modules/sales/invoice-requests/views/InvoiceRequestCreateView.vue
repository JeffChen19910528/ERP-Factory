<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { invoiceRequestsApi } from '../api'
import type { CreateInvoiceRequestRequest, InvoiceRequestLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  code: '',
  salesOrderId: '',
  shipmentId: '',
  currencyId: ''
})

const lines = ref<InvoiceRequestLineInput[]>([{ salesOrderLineId: '', productId: '', quantity: 1, unitPrice: 0 }])

function addLine() {
  lines.value.push({ salesOrderLineId: '', productId: '', quantity: 1, unitPrice: 0 })
}

function removeLine(index: number) {
  lines.value.splice(index, 1)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateInvoiceRequestRequest = {
      code: form.code,
      salesOrderId: form.salesOrderId,
      shipmentId: form.shipmentId,
      currencyId: form.currencyId,
      lines: lines.value
    }
    const id = await invoiceRequestsApi.create(request)
    router.push(`/sales/invoice-requests/${id}`)
  } catch {
    errorMessage.value = 'Failed to create invoice request. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="invoice-request-create">
    <h1>{{ t('invoiceRequest.newInvoiceRequest') }}</h1>

    <div class="invoice-request-create__field">
      <label for="code">{{ t('invoiceRequest.code') }}</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="invoice-request-create__field">
      <label for="salesOrderId">{{ t('invoiceRequest.salesOrder') }} Id</label>
      <InputText id="salesOrderId" v-model="form.salesOrderId" />
    </div>
    <div class="invoice-request-create__field">
      <label for="shipmentId">{{ t('invoiceRequest.shipment') }} Id</label>
      <InputText id="shipmentId" v-model="form.shipmentId" />
    </div>
    <div class="invoice-request-create__field">
      <label for="currencyId">{{ t('invoiceRequest.currency') }} Id</label>
      <InputText id="currencyId" v-model="form.currencyId" />
    </div>

    <h2>{{ t('invoiceRequest.lines') }}</h2>
    <div v-for="(line, index) in lines" :key="index" class="invoice-request-create__line">
      <InputText v-model="line.salesOrderLineId" placeholder="Sales Order Line Id" />
      <InputText v-model="line.productId" :placeholder="t('invoiceRequest.product') + ' Id'" />
      <InputNumber v-model="line.quantity" :placeholder="t('invoiceRequest.quantity')" />
      <InputNumber v-model="line.unitPrice" :placeholder="t('invoiceRequest.unitPrice')" :minFractionDigits="2" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="invoice-request-create__error">{{ errorMessage }}</p>

    <div class="invoice-request-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.invoice-request-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.invoice-request-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.invoice-request-create__error {
  color: var(--p-red-500, #e24c4c);
}
.invoice-request-create__actions {
  margin-top: 1rem;
}
</style>
