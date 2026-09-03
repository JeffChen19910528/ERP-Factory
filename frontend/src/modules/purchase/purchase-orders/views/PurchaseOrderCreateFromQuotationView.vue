<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { purchaseOrdersApi } from '../api'
import type { CreatePurchaseOrderFromSupplierQuotationLineInput, CreatePurchaseOrderFromSupplierQuotationRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  supplierQuotationId: '',
  expectedDeliveryDate: new Date(new Date().setDate(new Date().getDate() + 14)),
  incoterms: '',
  paymentTerms: '',
  remark: ''
})

const lines = ref<CreatePurchaseOrderFromSupplierQuotationLineInput[]>([
  { sourceSupplierQuotationLineId: '', warehouseId: '', orderQuantity: 1 }
])

function addLine() {
  lines.value.push({ sourceSupplierQuotationLineId: '', warehouseId: '', orderQuantity: 1 })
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
    const request: CreatePurchaseOrderFromSupplierQuotationRequest = {
      supplierQuotationId: form.supplierQuotationId,
      expectedDeliveryDate: toIsoDate(form.expectedDeliveryDate),
      incoterms: form.incoterms || null,
      paymentTerms: form.paymentTerms || null,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await purchaseOrdersApi.createFromSupplierQuotation(request)
    router.push(`/purchase/purchase-orders/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Purchase Order. The Supplier Quotation must be Accepted, and every requested quantity must be within its remaining outstanding amount.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="purchase-order-create">
    <h1>New Purchase Order from Supplier Quotation</h1>

    <div class="purchase-order-create__field">
      <label for="supplierQuotationId">Supplier Quotation Id</label>
      <InputText id="supplierQuotationId" v-model="form.supplierQuotationId" />
    </div>
    <div class="purchase-order-create__field">
      <label for="expectedDeliveryDate">Expected Delivery Date</label>
      <DatePicker id="expectedDeliveryDate" v-model="form.expectedDeliveryDate" />
    </div>
    <div class="purchase-order-create__field">
      <label for="incoterms">Incoterms</label>
      <InputText id="incoterms" v-model="form.incoterms" placeholder="Defaults to the quotation's own, if left blank" />
    </div>
    <div class="purchase-order-create__field">
      <label for="paymentTerms">Payment Terms</label>
      <InputText id="paymentTerms" v-model="form.paymentTerms" placeholder="Defaults to the quotation's own, if left blank" />
    </div>
    <div class="purchase-order-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <p class="purchase-order-create__hint">
      Each line orders against one of the Supplier Quotation's own lines. Order Quantity may be less than the full
      quoted quantity - the remainder stays available for a further Purchase Order later (Partial Order).
    </p>
    <div v-for="(line, index) in lines" :key="index" class="purchase-order-create__line">
      <InputText v-model="line.sourceSupplierQuotationLineId" placeholder="Supplier Quotation Line Id" />
      <InputText v-model="line.warehouseId" placeholder="Warehouse Id" />
      <InputNumber v-model="line.orderQuantity" placeholder="Order Qty" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="purchase-order-create__error">{{ errorMessage }}</p>

    <div class="purchase-order-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.purchase-order-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.purchase-order-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.purchase-order-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.purchase-order-create__error {
  color: var(--p-red-500, #e24c4c);
}
.purchase-order-create__actions {
  margin-top: 1rem;
}
</style>
