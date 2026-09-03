<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import DatePicker from 'primevue/datepicker'
import Dropdown from 'primevue/dropdown'
import Button from 'primevue/button'
import { purchaseRequestsApi } from '../api'
import type { CreatePurchaseRequestRequest, PurchaseRequestLineInput, PurchaseRequestPriority } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const priorityOptions: PurchaseRequestPriority[] = ['Low', 'Medium', 'High', 'Urgent']

const form = reactive({
  code: '',
  departmentId: '',
  priority: 'Medium' as PurchaseRequestPriority,
  requiredDate: new Date(),
  costCenter: '',
  budgetReference: '',
  remark: ''
})

const lines = ref<PurchaseRequestLineInput[]>([{ productId: '', quantity: 1, warehouseId: '', description: '' }])

function addLine() {
  lines.value.push({ productId: '', quantity: 1, warehouseId: '', description: '' })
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
    const request: CreatePurchaseRequestRequest = {
      code: form.code,
      departmentId: form.departmentId,
      priority: form.priority,
      requiredDate: toIsoDate(form.requiredDate),
      costCenter: form.costCenter || null,
      budgetReference: form.budgetReference || null,
      remark: form.remark || null,
      lines: lines.value
    }
    const id = await purchaseRequestsApi.create(request)
    router.push(`/purchase/purchase-requests/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create purchase request. Check the fields and try again.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="purchase-request-create">
    <h1>New Purchase Request</h1>

    <div class="purchase-request-create__field">
      <label for="code">Code</label>
      <InputText id="code" v-model="form.code" />
    </div>
    <div class="purchase-request-create__field">
      <label for="departmentId">Department Id</label>
      <InputText id="departmentId" v-model="form.departmentId" />
    </div>
    <div class="purchase-request-create__field">
      <label for="priority">Priority</label>
      <Dropdown id="priority" v-model="form.priority" :options="priorityOptions" />
    </div>
    <div class="purchase-request-create__field">
      <label for="requiredDate">Required Date</label>
      <DatePicker id="requiredDate" v-model="form.requiredDate" />
    </div>
    <div class="purchase-request-create__field">
      <label for="costCenter">Cost Center</label>
      <InputText id="costCenter" v-model="form.costCenter" />
    </div>
    <div class="purchase-request-create__field">
      <label for="budgetReference">Budget Reference</label>
      <InputText id="budgetReference" v-model="form.budgetReference" />
    </div>
    <div class="purchase-request-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Lines</h2>
    <div v-for="(line, index) in lines" :key="index" class="purchase-request-create__line">
      <InputText v-model="line.productId" placeholder="Product Id" />
      <InputNumber v-model="line.quantity" placeholder="Qty" />
      <InputText v-model="line.warehouseId" placeholder="Warehouse Id" />
      <InputText v-model="line.description" placeholder="Description" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeLine(index)" />
    </div>
    <Button label="Add Line" icon="pi pi-plus" text @click="addLine" />

    <p v-if="errorMessage" class="purchase-request-create__error">{{ errorMessage }}</p>

    <div class="purchase-request-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.purchase-request-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.purchase-request-create__line {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.purchase-request-create__error {
  color: var(--p-red-500, #e24c4c);
}
.purchase-request-create__actions {
  margin-top: 1rem;
}
</style>
