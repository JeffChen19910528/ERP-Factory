<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { salesReturnsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import type { SalesReturnDto } from '../types'

/**
 * Approve/Reject go through the Workflow module's own instance API using this return's own
 * `workflowInstanceId` - there is no Approve/Reject endpoint on SalesReturnsController, the same
 * pattern QuotationDetailView established.
 */
const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const salesReturn = ref<SalesReturnDto | null>(null)
const busy = ref(false)
const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  salesReturn.value = await salesReturnsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await salesReturnsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await salesReturnsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!salesReturn.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(salesReturn.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!salesReturn.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(salesReturn.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="salesReturn" class="sales-return-detail">
    <div class="sales-return-detail__header">
      <h1>{{ salesReturn.code }}</h1>
      <Tag :value="salesReturn.status" />
    </div>

    <dl class="sales-return-detail__meta">
      <dt>{{ t('salesReturn.totalAmount') }}</dt>
      <dd>{{ salesReturn.totalAmount }}</dd>
      <dt>{{ t('salesReturn.returnDate') }}</dt>
      <dd>{{ salesReturn.returnDate }}</dd>
      <dt>{{ t('salesReturn.warehouse') }}</dt>
      <dd>{{ salesReturn.warehouseId }}</dd>
      <dt v-if="salesReturn.reason">{{ t('salesReturn.reason') }}</dt>
      <dd v-if="salesReturn.reason">{{ salesReturn.reason }}</dd>
    </dl>

    <DataTable :value="salesReturn.lines">
      <Column field="productId" :header="t('salesReturn.product')" />
      <Column field="quantity" :header="t('salesReturn.quantity')" />
      <Column field="unitPrice" :header="t('salesReturn.unitPrice')" />
      <Column field="lineTotal" :header="t('salesReturn.lineTotal')" />
    </DataTable>

    <div class="sales-return-detail__actions">
      <Button
        v-if="salesReturn.status === 'Draft' && auth.hasPermission('Sales.Return.Submit')"
        :label="t('salesReturn.submit')"
        :loading="busy"
        @click="submit"
      />
      <template v-if="salesReturn.status === 'Submitted' && salesReturn.workflowInstanceId">
        <Button :label="t('salesReturn.approve')" severity="success" :loading="busy" @click="approve" />
        <Button :label="t('salesReturn.reject')" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="!['Approved', 'Rejected', 'Cancelled'].includes(salesReturn.status) && auth.hasPermission('Sales.Return.Update')"
        :label="t('salesReturn.cancel')"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <Dialog v-model:visible="showRejectDialog" :header="t('salesReturn.reject')" modal>
      <InputText v-model="rejectReason" :placeholder="t('salesReturn.reason')" />
      <template #footer>
        <Button :label="t('salesReturn.reject')" severity="danger" @click="reject" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.sales-return-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.sales-return-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.sales-return-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
