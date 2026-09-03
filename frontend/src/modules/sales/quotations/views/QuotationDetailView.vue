<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import { quotationsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import type { QuotationDto } from '../types'

const route = useRoute()
const router = useRouter()
const quotation = ref<QuotationDto | null>(null)
const busy = ref(false)
const showRejectDialog = ref(false)
const rejectReason = ref('')
const showConvertDialog = ref(false)
const deliveryDate = ref(new Date())

const id = route.params.id as string

async function load() {
  quotation.value = await quotationsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await quotationsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await quotationsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!quotation.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(quotation.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!quotation.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(quotation.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function convert() {
  busy.value = true
  try {
    const salesOrderId = await quotationsApi.convert(id, deliveryDate.value.toISOString().slice(0, 10))
    showConvertDialog.value = false
    router.push(`/sales/orders/${salesOrderId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="quotation" class="quotation-detail">
    <div class="quotation-detail__header">
      <h1>{{ quotation.code }}</h1>
      <Tag :value="quotation.status" />
    </div>

    <dl class="quotation-detail__meta">
      <dt>Total Amount</dt>
      <dd>{{ quotation.totalAmount }}</dd>
      <dt>Quotation Date</dt>
      <dd>{{ quotation.quotationDate }}</dd>
      <dt>Expiry Date</dt>
      <dd>{{ quotation.expiryDate }}</dd>
    </dl>

    <DataTable :value="quotation.lines">
      <Column field="productId" header="Product" />
      <Column field="quantity" header="Qty" />
      <Column field="unitPrice" header="Unit Price" />
      <Column field="discountPercentage" header="Discount %" />
      <Column field="lineTotal" header="Line Total" />
    </DataTable>

    <div class="quotation-detail__actions">
      <Button v-if="quotation.status === 'Draft'" label="Submit for Approval" :loading="busy" @click="submit" />
      <template v-if="quotation.status === 'Submitted' && quotation.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button v-if="quotation.status === 'Approved'" label="Convert to Sales Order" :loading="busy" @click="showConvertDialog = true" />
      <Button
        v-if="!['Converted', 'Cancelled', 'Expired'].includes(quotation.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
    </div>

    <Dialog v-model:visible="showRejectDialog" header="Reject Quotation" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Reject" severity="danger" @click="reject" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showConvertDialog" header="Convert to Sales Order" modal>
      <label for="deliveryDate">Delivery Date</label>
      <DatePicker id="deliveryDate" v-model="deliveryDate" />
      <template #footer>
        <Button label="Convert" @click="convert" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.quotation-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.quotation-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.quotation-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
