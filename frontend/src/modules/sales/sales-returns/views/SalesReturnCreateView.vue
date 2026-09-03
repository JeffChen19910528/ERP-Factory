<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { salesReturnsApi } from '../api'
import type { CreateSalesReturnRequest, SalesReturnLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  code: '',
  salesOrderId: '',
  warehouseId: '',
  returnDate: new Date(),
  reason: ''
})

const lines = ref<SalesReturnLineInput[]>([{ salesOrderLineId: '', productId: '', quantity: 1, unitPrice: 0, reason: '' }])

function addLine() {
  lines.value.push({ salesOrderLineId: '', productId: '', quantity: 1, unitPrice: 0, reason: '' })
}

function removeLine(index: number) {
  lines.value.splice(index, 1)
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateSalesReturnRequest = {
      code: form.code,
      salesOrderId: form.salesOrderId,
      warehouseId: form.warehouseId,
      returnDate: toIsoDate(form.returnDate),
      reason: form.reason || null,
      lines: lines.value
    }
    const id = await salesReturnsApi.create(request)
    router.push(`/sales/returns/${id}`)
  } catch {
    errorMessage.value = 'Failed to create sales return. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="sales-return-create">
    <h1>{{ t('salesReturn.newReturn') }}</h1>

    <div class="sales-return-create__field">
      <label for="code">{{ t('salesReturn.code') }}</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="sales-return-create__field">
      <label for="salesOrderId">{{ t('salesReturn.salesOrder') }} Id</label>
      <InputText id="salesOrderId" v-model="form.salesOrderId" />
    </div>
    <div class="sales-return-create__field">
      <label for="warehouseId">{{ t('salesReturn.warehouse') }} Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="sales-return-create__field">
      <label for="returnDate">{{ t('salesReturn.returnDate') }}</label>
      <DatePicker id="returnDate" v-model="form.returnDate" />
    </div>
    <div class="sales-return-create__field">
      <label for="reason">{{ t('salesReturn.reason') }}</label>
      <InputText id="reason" v-model="form.reason" />
    </div>

    <h2>{{ t('salesReturn.lines') }}</h2>
    <div v-for="(line, index) in lines" :key="index" class="sales-return-create__line">
      <InputText v-model="line.salesOrderLineId" placeholder="Sales Order Line Id" />
      <InputText v-model="line.productId" :placeholder="t('salesReturn.product') + ' Id'" />
      <InputNumber v-model="line.quantity" :placeholder="t('salesReturn.quantity')" />
      <InputNumber v-model="line.unitPrice" :placeholder="t('salesReturn.unitPrice')" :minFractionDigits="2" />
      <InputText v-model="line.reason" :placeholder="t('salesReturn.reason')" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="sales-return-create__error">{{ errorMessage }}</p>

    <div class="sales-return-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.sales-return-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.sales-return-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.sales-return-create__error {
  color: var(--p-red-500, #e24c4c);
}
.sales-return-create__actions {
  margin-top: 1rem;
}
</style>
