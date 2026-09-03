<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { salesOrdersApi } from '../api'
import type { CreateSalesOrderRequest, SalesOrderLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  customerId: '',
  warehouseId: '',
  currencyId: '',
  priceListId: '',
  exchangeRate: 1,
  orderDate: new Date(),
  deliveryDate: new Date(),
  documentDiscountPercentage: 0,
  remark: ''
})

const lines = ref<SalesOrderLineInput[]>([{ productId: '', quantity: 1, unitPrice: null, discountPercentage: 0 }])

function addLine() {
  lines.value.push({ productId: '', quantity: 1, unitPrice: null, discountPercentage: 0 })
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
    const request: CreateSalesOrderRequest = {
      customerId: form.customerId,
      warehouseId: form.warehouseId,
      currencyId: form.currencyId,
      priceListId: form.priceListId || null,
      exchangeRate: form.exchangeRate,
      orderDate: toIsoDate(form.orderDate),
      deliveryDate: toIsoDate(form.deliveryDate),
      documentDiscountPercentage: form.documentDiscountPercentage,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await salesOrdersApi.create(request)
    router.push(`/sales/orders/${id}`)
  } catch {
    errorMessage.value = 'Failed to create sales order. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="sales-order-create">
    <h1>{{ t('salesOrder.newOrder') }}</h1>

    <div class="sales-order-create__field">
      <label for="customerId">{{ t('salesOrder.customer') }} Id</label>
      <InputText id="customerId" v-model="form.customerId" />
    </div>
    <div class="sales-order-create__field">
      <label for="warehouseId">{{ t('salesOrder.warehouse') }} Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="sales-order-create__field">
      <label for="currencyId">{{ t('salesOrder.currency') }} Id</label>
      <InputText id="currencyId" v-model="form.currencyId" />
    </div>
    <div class="sales-order-create__field">
      <label for="priceListId">{{ t('salesOrder.priceList') }} Id (optional)</label>
      <InputText id="priceListId" v-model="form.priceListId" />
    </div>
    <div class="sales-order-create__field">
      <label for="exchangeRate">{{ t('salesOrder.exchangeRate') }}</label>
      <InputNumber id="exchangeRate" v-model="form.exchangeRate" :minFractionDigits="2" />
    </div>
    <div class="sales-order-create__field">
      <label for="orderDate">{{ t('salesOrder.orderDate') }}</label>
      <DatePicker id="orderDate" v-model="form.orderDate" />
    </div>
    <div class="sales-order-create__field">
      <label for="deliveryDate">{{ t('salesOrder.deliveryDate') }}</label>
      <DatePicker id="deliveryDate" v-model="form.deliveryDate" />
    </div>
    <div class="sales-order-create__field">
      <label for="documentDiscountPercentage">{{ t('salesOrder.documentDiscount') }}</label>
      <InputNumber id="documentDiscountPercentage" v-model="form.documentDiscountPercentage" suffix="%" />
    </div>
    <div class="sales-order-create__field">
      <label for="remark">{{ t('salesOrder.remark') }}</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>{{ t('salesOrder.lines') }}</h2>
    <div v-for="(line, index) in lines" :key="index" class="sales-order-create__line">
      <InputText v-model="line.productId" :placeholder="t('salesOrder.product') + ' Id'" />
      <InputNumber v-model="line.quantity" :placeholder="t('salesOrder.quantity')" />
      <InputNumber v-model="line.unitPrice" :placeholder="t('salesOrder.unitPrice')" :minFractionDigits="2" />
      <InputNumber v-model="line.discountPercentage" :placeholder="t('salesOrder.discount')" />
      <InputText v-model="line.taxProfileId" :placeholder="t('salesOrder.tax') + ' Id (optional)'" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button :label="t('salesOrder.addLine')" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="sales-order-create__error">{{ errorMessage }}</p>

    <div class="sales-order-create__actions">
      <Button :label="t('salesOrder.save')" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.sales-order-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.sales-order-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.sales-order-create__error {
  color: var(--p-red-500, #e24c4c);
}
.sales-order-create__actions {
  margin-top: 1rem;
}
</style>
