<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { supplierQuotationsApi } from '../api'
import type { CreateSupplierQuotationRequest, SupplierQuotationLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  rfqId: '',
  supplierId: '',
  currencyId: '',
  exchangeRate: 1,
  validUntil: new Date(new Date().setDate(new Date().getDate() + 14)),
  deliveryLeadTimeDays: 7,
  incoterms: '',
  paymentTerms: '',
  remark: ''
})

const lines = ref<SupplierQuotationLineInput[]>([{ productId: '', quantity: 1, unitPrice: 0, discountPercentage: 0 }])

function addLine() {
  lines.value.push({ productId: '', quantity: 1, unitPrice: 0, discountPercentage: 0 })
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
    const request: CreateSupplierQuotationRequest = {
      rfqId: form.rfqId,
      supplierId: form.supplierId,
      currencyId: form.currencyId,
      exchangeRate: form.exchangeRate,
      validUntil: toIsoDate(form.validUntil),
      deliveryLeadTimeDays: form.deliveryLeadTimeDays,
      incoterms: form.incoterms || null,
      paymentTerms: form.paymentTerms || null,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await supplierQuotationsApi.create(request)
    router.push(`/purchase/supplier-quotations/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Supplier Quotation. Every line product must be on the referenced RFQ.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="supplier-quotation-create">
    <h1>New Supplier Quotation</h1>

    <div class="supplier-quotation-create__field">
      <label for="rfqId">RFQ Id</label>
      <InputText id="rfqId" v-model="form.rfqId" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="supplierId">Supplier Id</label>
      <InputText id="supplierId" v-model="form.supplierId" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="currencyId">Currency Id</label>
      <InputText id="currencyId" v-model="form.currencyId" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="exchangeRate">Exchange Rate</label>
      <InputNumber id="exchangeRate" v-model="form.exchangeRate" :minFractionDigits="2" :maxFractionDigits="8" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="validUntil">Valid Until</label>
      <DatePicker id="validUntil" v-model="form.validUntil" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="deliveryLeadTimeDays">Delivery Lead Time (days)</label>
      <InputNumber id="deliveryLeadTimeDays" v-model="form.deliveryLeadTimeDays" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="incoterms">Incoterms</label>
      <InputText id="incoterms" v-model="form.incoterms" placeholder="e.g. FOB, CIF" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="paymentTerms">Payment Terms</label>
      <InputText id="paymentTerms" v-model="form.paymentTerms" placeholder="e.g. Net 30" />
    </div>
    <div class="supplier-quotation-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <p class="supplier-quotation-create__hint">Every Product Id must appear on the referenced RFQ's own lines.</p>
    <div v-for="(line, index) in lines" :key="index" class="supplier-quotation-create__line">
      <InputText v-model="line.productId" placeholder="Product Id" />
      <InputNumber v-model="line.quantity" placeholder="Qty" />
      <InputNumber v-model="line.unitPrice" placeholder="Unit Price" :minFractionDigits="2" :maxFractionDigits="4" />
      <InputNumber v-model="line.discountPercentage" placeholder="Discount %" suffix="%" />
      <InputText v-model="line.taxProfileId" placeholder="Tax Profile Id (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="supplier-quotation-create__error">{{ errorMessage }}</p>

    <div class="supplier-quotation-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.supplier-quotation-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.supplier-quotation-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.supplier-quotation-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.supplier-quotation-create__error {
  color: var(--p-red-500, #e24c4c);
}
.supplier-quotation-create__actions {
  margin-top: 1rem;
}
</style>
