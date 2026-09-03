<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import Button from 'primevue/button'
import { cycleCountPlansApi } from '../api'
import type { CreateCycleCountPlanRequest, CreateCycleCountTaskInput } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  warehouseId: '',
  planDate: new Date(),
  remark: ''
})

const tasks = ref<CreateCycleCountTaskInput[]>([{ productId: '', lotNumber: '', batchNumber: '', remark: '' }])

function addTask() {
  tasks.value.push({ productId: '', lotNumber: '', batchNumber: '', remark: '' })
}

function removeTask(index: number) {
  tasks.value.splice(index, 1)
}

function toIsoDate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateCycleCountPlanRequest = {
      warehouseId: form.warehouseId,
      planDate: toIsoDate(form.planDate),
      remark: form.remark || null,
      tasks: tasks.value
    }
    const id = await cycleCountPlansApi.create(request)
    router.push(`/inventory/cycle-counts/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Cycle Count Plan. The Warehouse and every Product must exist and be Active.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="cycle-count-create">
    <h1>New Cycle Count Plan</h1>
    <p class="cycle-count-create__hint">
      System Quantity is resolved automatically from the current Stock Ledger for each Product/Lot - it is
      never entered here.
    </p>

    <div class="cycle-count-create__field">
      <label for="warehouseId">Warehouse Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="cycle-count-create__field">
      <label for="planDate">Plan Date</label>
      <DatePicker id="planDate" v-model="form.planDate" />
    </div>
    <div class="cycle-count-create__field">
      <label for="remark">Remark</label>
      <InputText id="remark" v-model="form.remark" />
    </div>

    <h2>Tasks</h2>
    <div v-for="(task, index) in tasks" :key="index" class="cycle-count-create__task">
      <InputText v-model="task.productId" placeholder="Product Id" />
      <InputText v-model="task.lotNumber" placeholder="Lot Number (optional)" />
      <InputText v-model="task.batchNumber" placeholder="Batch Number (optional)" />
      <InputText v-model="task.remark" placeholder="Remark (optional)" />
      <Button icon="pi pi-trash" severity="danger" text @click="removeTask(index)" />
    </div>
    <Button label="Add Task" icon="pi pi-plus" text @click="addTask" />

    <p v-if="errorMessage" class="cycle-count-create__error">{{ errorMessage }}</p>

    <div class="cycle-count-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.cycle-count-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
  margin-bottom: 1rem;
}
.cycle-count-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.cycle-count-create__task {
  display: flex;
  gap: 0.5rem;
  align-items: center;
  margin-bottom: 0.5rem;
}
.cycle-count-create__error {
  color: var(--p-red-500, #e24c4c);
}
.cycle-count-create__actions {
  margin-top: 1rem;
}
</style>
