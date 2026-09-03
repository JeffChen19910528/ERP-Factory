<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { salesOrdersApi } from '../api'
import type { SalesOrderDto } from '../types'

/**
 * Approve/Reject/Recall/Delegate/Escalate/Override all live on the Sales Order Approval feature's own
 * pages (modules/sales/approvals/views/ApprovalDetailView.vue) - this page only starts the process
 * (Submit) and links to it, mirroring the backend split between SalesOrdersController (the order
 * itself) and SalesOrderApprovalsController (its approval).
 */
const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const order = ref<SalesOrderDto | null>(null)
const busy = ref(false)

const id = route.params.id as string

async function load() {
  order.value = await salesOrdersApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await salesOrdersApi.submit(id)
    router.push(`/sales/orders/${id}/approval`)
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await salesOrdersApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function close() {
  busy.value = true
  try {
    await salesOrdersApi.close(id)
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="order" class="sales-order-detail">
    <div class="sales-order-detail__header">
      <h1>{{ order.code }}</h1>
      <Tag :value="order.status" />
      <Button
        v-if="order.status === 'Draft' && auth.hasPermission('Sales.Order.Update')"
        label="Edit"
        text
        @click="router.push(`/sales/orders/${id}/edit`)"
      />
      <Button
        v-if="order.status !== 'Draft'"
        label="View Approval"
        text
        icon="pi pi-list-check"
        @click="router.push(`/sales/orders/${id}/approval`)"
      />
    </div>

    <dl class="sales-order-detail__meta">
      <dt>{{ t('salesOrder.total') }}</dt>
      <dd>{{ order.totalAmount }} ({{ t('salesOrder.documentDiscount') }}: {{ order.documentDiscountPercentage }}%)</dd>
      <dt>{{ t('salesOrder.orderDate') }}</dt>
      <dd>{{ order.orderDate }}</dd>
      <dt>{{ t('salesOrder.deliveryDate') }}</dt>
      <dd>{{ order.deliveryDate }}</dd>
    </dl>

    <DataTable :value="order.lines">
      <Column field="productId" :header="t('salesOrder.product')" />
      <Column field="quantity" :header="t('salesOrder.quantity')" />
      <Column field="unitPrice" :header="t('salesOrder.unitPrice')" />
      <Column field="discountPercentage" :header="t('salesOrder.discount')" />
      <Column field="taxAmount" header="Tax" />
      <Column field="lineTotal" header="Line Total" />
    </DataTable>

    <div class="sales-order-detail__actions">
      <Button
        v-if="order.status === 'Draft' && auth.hasPermission('Sales.Order.Submit')"
        :label="t('salesOrder.submit')"
        :loading="busy"
        @click="submit"
      />
      <Button
        v-if="order.status === 'Approved' && auth.hasPermission('Sales.Order.Update')"
        :label="t('salesOrder.close')"
        :loading="busy"
        @click="close"
      />
      <Button
        v-if="!['Cancelled', 'Closed', 'Rejected'].includes(order.status) && auth.hasPermission('Sales.Order.Update')"
        :label="t('salesOrder.cancel')"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>
  </div>
</template>

<style scoped>
.sales-order-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.sales-order-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.sales-order-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
