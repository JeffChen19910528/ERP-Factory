<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { quotationsApi } from '../api'
import type { CreateQuotationRequest, QuotationLineInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  code: '',
  customerId: '',
  warehouseId: '',
  currencyId: '',
  exchangeRate: 1,
  quotationDate: new Date(),
  expiryDate: new Date(),
  remark: ''
})

const lines = ref<QuotationLineInput[]>([{ productId: '', quantity: 1, unitPrice: 0, discountPercentage: 0 }])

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
    const request: CreateQuotationRequest = {
      code: form.code,
      customerId: form.customerId,
      warehouseId: form.warehouseId,
      currencyId: form.currencyId,
      exchangeRate: form.exchangeRate,
      quotationDate: toIsoDate(form.quotationDate),
      expiryDate: toIsoDate(form.expiryDate),
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await quotationsApi.create(request)
    router.push(`/sales/quotations/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create quotation. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="quotation-create">
    <h1>New Quotation</h1>

    <div class="quotation-create__field">
      <label for="code">Code</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="quotation-create__field">
      <label for="customerId">Customer Id</label>
      <InputText id="customerId" v-model="form.customerId" />
    </div>
    <div class="quotation-create__field">
      <label for="warehouseId">Warehouse Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="quotation-create__field">
      <label for="currencyId">Currency Id</label>
      <InputText id="currencyId" v-model="form.currencyId" />
    </div>
    <div class="quotation-create__field">
      <label for="exchangeRate">Exchange Rate</label>
      <InputNumber id="exchangeRate" v-model="form.exchangeRate" :minFractionDigits="2" />
    </div>
    <div class="quotation-create__field">
      <label for="quotationDate">Quotation Date</label>
      <DatePicker id="quotationDate" v-model="form.quotationDate" />
    </div>
    <div class="quotation-create__field">
      <label for="expiryDate">Expiry Date</label>
      <DatePicker id="expiryDate" v-model="form.expiryDate" />
    </div>
    <div class="quotation-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="quotation-create__line">
      <InputText v-model="line.productId" placeholder="Product Id" />
      <InputNumber v-model="line.quantity" placeholder="Qty" />
      <InputNumber v-model="line.unitPrice" placeholder="Unit Price" :minFractionDigits="2" />
      <InputNumber v-model="line.discountPercentage" placeholder="Discount %" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="quotation-create__error">{{ errorMessage }}</p>

    <div class="quotation-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.quotation-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.quotation-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.quotation-create__error {
  color: var(--p-red-500, #e24c4c);
}
.quotation-create__actions {
  margin-top: 1rem;
}
</style>
