<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Button from 'primevue/button'
import { t } from '../../../../i18n/en'
import { salesOrdersApi } from '../api'
import type { SalesOrderDto } from '../types'

/**
 * A Sales Order can only be edited (lines added) while Draft - AddSalesOrderLineCommand enforces this
 * server-side (SalesOrder.EnsureEditable). There is no line-removal endpoint yet (documented as
 * deferred in the module README), so this page only supports adding new lines to an existing Draft.
 */
const route = useRoute()
const router = useRouter()
const order = ref<SalesOrderDto | null>(null)
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const id = route.params.id as string

const newLine = reactive({
  productId: '',
  quantity: 1,
  unitPrice: null as number | null,
  discountPercentage: 0,
  taxProfileId: ''
})

async function load() {
  order.value = await salesOrdersApi.getById(id)
}

async function addLine() {
  saving.value = true
  errorMessage.value = null
  try {
    await salesOrdersApi.addLine(id, {
      productId: newLine.productId,
      quantity: newLine.quantity,
      unitPrice: newLine.unitPrice,
      discountPercentage: newLine.discountPercentage,
      taxProfileId: newLine.taxProfileId || null
    })
    newLine.productId = ''
    newLine.quantity = 1
    newLine.unitPrice = null
    newLine.discountPercentage = 0
    newLine.taxProfileId = ''
    await load()
  } catch {
    errorMessage.value = 'Failed to add line. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="order" class="sales-order-edit">
    <h1>{{ order.code }} - Edit</h1>

    <DataTable :value="order.lines">
      <Column field="productId" :header="t('salesOrder.product')" />
      <Column field="quantity" :header="t('salesOrder.quantity')" />
      <Column field="unitPrice" :header="t('salesOrder.unitPrice')" />
      <Column field="discountPercentage" :header="t('salesOrder.discount')" />
      <Column field="lineTotal" header="Line Total" />
    </DataTable>

    <h2>{{ t('salesOrder.addLineButton') }}</h2>
    <div class="sales-order-edit__line">
      <InputText v-model="newLine.productId" :placeholder="t('salesOrder.product') + ' Id'" />
      <InputNumber v-model="newLine.quantity" :placeholder="t('salesOrder.quantity')" />
      <InputNumber v-model="newLine.unitPrice" :placeholder="t('salesOrder.unitPrice')" :minFractionDigits="2" />
      <InputNumber v-model="newLine.discountPercentage" :placeholder="t('salesOrder.discount')" />
      <InputText v-model="newLine.taxProfileId" :placeholder="t('salesOrder.tax') + ' Id (optional)'" />
      <Button :label="t('salesOrder.addLine')" :loading="saving" @click="addLine" />
    </div>

    <p v-if="errorMessage" class="sales-order-edit__error">{{ errorMessage }}</p>

    <Button label="Done" text @click="router.push(`/sales/orders/${id}`)" />
  </div>
</template>

<style scoped>
.sales-order-edit__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 1rem;
}
.sales-order-edit__error {
  color: var(--p-red-500, #e24c4c);
}
</style>
