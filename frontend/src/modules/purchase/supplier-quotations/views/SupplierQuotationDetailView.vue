<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { supplierQuotationsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { SupplierQuotationDto } from '../types'

const route = useRoute()
const router = useRouter()
const quotation = ref<SupplierQuotationDto | null>(null)
const busy = ref(false)

const showReviseDialog = ref(false)
const newValidUntil = ref(new Date(new Date().setDate(new Date().getDate() + 14)))

const showRejectDialog = ref(false)
const rejectReason = ref('')

const id = route.params.id as string

async function load() {
  quotation.value = await supplierQuotationsApi.getById(id)
}

async function submit() {
  busy.value = true
  try {
    await supplierQuotationsApi.submit(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await supplierQuotationsApi.cancel(id)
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

async function revise() {
  busy.value = true
  try {
    const newId = await supplierQuotationsApi.revise(id, { newValidUntil: newValidUntil.value.toISOString().slice(0, 10) })
    showReviseDialog.value = false
    router.push(`/purchase/supplier-quotations/${newId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="quotation" class="supplier-quotation-detail">
    <div class="supplier-quotation-detail__header">
      <h1>{{ quotation.code }}</h1>
      <Tag :value="quotation.status" />
    </div>

    <dl class="supplier-quotation-detail__meta">
      <dt>RFQ</dt>
      <dd>
        <router-link :to="`/purchase/rfqs/${quotation.rfqId}`">{{ quotation.rfqId }}</router-link>
      </dd>
      <dt>Supplier</dt>
      <dd>{{ quotation.supplierId }}</dd>
      <dt>Valid Until</dt>
      <dd>{{ quotation.validUntil }}</dd>
      <dt>Delivery Lead Time</dt>
      <dd>{{ quotation.deliveryLeadTimeDays }} days</dd>
      <dt>Incoterms</dt>
      <dd>{{ quotation.incoterms ?? '-' }}</dd>
      <dt>Payment Terms</dt>
      <dd>{{ quotation.paymentTerms ?? '-' }}</dd>
      <dt>Currency</dt>
      <dd>{{ quotation.currencyId }} @ {{ quotation.exchangeRate }}</dd>
      <template v-if="quotation.previousSupplierQuotationId">
        <dt>Revised From</dt>
        <dd>
          <router-link :to="`/purchase/supplier-quotations/${quotation.previousSupplierQuotationId}`">{{ quotation.previousSupplierQuotationId }}</router-link>
        </dd>
      </template>
    </dl>

    <h2>Lines</h2>
    <DataTable :value="quotation.lines">
      <Column field="productId" header="Product" />
      <Column field="quantity" header="Qty" />
      <Column field="unitPrice" header="Unit Price" />
      <Column field="discountPercentage" header="Discount %" />
      <Column field="taxProfileId" header="Tax Profile" />
      <Column field="lineTotal" header="Line Total" />
    </DataTable>

    <div class="supplier-quotation-detail__actions">
      <Button v-if="quotation.status === 'Draft'" label="Submit for Review" :loading="busy" @click="submit" />
      <template v-if="quotation.status === 'Submitted' && quotation.workflowInstanceId">
        <Button label="Accept" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="['Draft', 'Submitted'].includes(quotation.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
      <Button
        v-if="quotation.status !== 'Draft'"
        label="Revise"
        severity="secondary"
        :loading="busy"
        @click="showReviseDialog = true"
      />
      <Button
        label="Compare against other RFQ quotations"
        severity="info"
        text
        @click="router.push(`/purchase/rfqs/${quotation.rfqId}/supplier-quotations/comparison`)"
      />
    </div>

    <Dialog v-model:visible="showReviseDialog" header="Revise Supplier Quotation" modal>
      <label for="newValidUntil">New Valid Until</label>
      <DatePicker id="newValidUntil" v-model="newValidUntil" />
      <template #footer>
        <Button label="Create Revision" :loading="busy" @click="revise" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRejectDialog" header="Reject Supplier Quotation" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Purchase.SupplierQuotation" :entity-id="id" />
  </div>
</template>

<style scoped>
.supplier-quotation-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.supplier-quotation-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.supplier-quotation-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
  flex-wrap: wrap;
}
</style>
