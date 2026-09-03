<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import { warehouseTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { WAREHOUSE_TASK_PRIORITIES, WAREHOUSE_TASK_TYPES, type CreateWarehouseTaskRequest, type WarehouseTaskDto, type WarehouseTaskPriority, type WarehouseTaskType } from '../types'

const router = useRouter()
const auth = useAuthStore()
const tasks = ref<WarehouseTaskDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreateWarehouseTaskRequest>({
  taskType: 'PutAway' as WarehouseTaskType,
  warehouseId: '',
  productId: '',
  quantity: 1,
  lotNumber: '',
  batchNumber: '',
  serialNumbers: '',
  sourceBinId: '',
  destinationBinId: '',
  priority: 'Medium' as WarehouseTaskPriority,
  sourceReferenceType: '',
  sourceReferenceId: '',
  remark: ''
})

function resetForm() {
  form.taskType = 'PutAway'
  form.warehouseId = ''
  form.productId = ''
  form.quantity = 1
  form.lotNumber = ''
  form.batchNumber = ''
  form.serialNumbers = ''
  form.sourceBinId = ''
  form.destinationBinId = ''
  form.priority = 'Medium'
  form.sourceReferenceType = ''
  form.sourceReferenceId = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await warehouseTasksApi.search()
    tasks.value = result.items
  } finally {
    loading.value = false
  }
}

function openCreateDialog() {
  resetForm()
  errorMessage.value = null
  showCreateDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    await warehouseTasksApi.create({
      ...form,
      lotNumber: form.lotNumber || null,
      batchNumber: form.batchNumber || null,
      serialNumbers: form.serialNumbers || null,
      sourceBinId: form.sourceBinId || null,
      destinationBinId: form.destinationBinId || null,
      sourceReferenceType: form.sourceReferenceType || null,
      sourceReferenceId: form.sourceReferenceId || null,
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Warehouse Task. The Warehouse/Product must exist and be Active, and any Bin supplied must belong to this Warehouse (Source and Destination must differ).'
  } finally {
    saving.value = false
  }
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Cancelled':
      return 'danger'
    case 'InProgress':
      return 'info'
    case 'Assigned':
      return 'warn'
    default:
      return 'secondary'
  }
}

function prioritySeverity(priority: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (priority) {
    case 'Urgent':
      return 'danger'
    case 'High':
      return 'warn'
    case 'Medium':
      return 'secondary'
    default:
      return 'success'
  }
}

onMounted(load)
</script>

<template>
  <div class="warehouse-task-list">
    <div class="warehouse-task-list__header">
      <h1>Warehouse Tasks</h1>
      <Button
        v-if="auth.hasPermission('WarehouseManagement.WarehouseTask.Create')"
        label="New Task"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="warehouse-task-list__hint">
      Put-away, Picking, Movement, and Replenishment tasks move stock between Bins inside one Warehouse.
      Completing a Task never posts to the Inventory Stock Ledger - a Bin-to-Bin move has no Warehouse-level
      On-Hand effect.
    </p>

    <p v-if="errorMessage" class="warehouse-task-list__error">{{ errorMessage }}</p>

    <DataTable :value="tasks" :loading="loading" dataKey="id" @row-click="(e) => router.push(`/warehouse-management/warehouse-tasks/${e.data.id}`)">
      <Column field="taskType" header="Type" />
      <Column field="productId" header="Product" />
      <Column field="quantity" header="Qty" />
      <Column header="Priority">
        <template #body="{ data }">
          <Tag :value="data.priority" :severity="prioritySeverity(data.priority)" />
        </template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="assignedToUserName" header="Assigned To">
        <template #body="{ data }">{{ data.assignedToUserName ?? '-' }}</template>
      </Column>
      <Column field="sourceReferenceType" header="Source Document">
        <template #body="{ data }">{{ data.sourceReferenceType ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Warehouse Task" modal :style="{ width: '34rem' }">
      <div class="warehouse-task-list__field">
        <label for="taskType">Task Type</label>
        <Select id="taskType" v-model="form.taskType" :options="WAREHOUSE_TASK_TYPES" />
      </div>
      <div class="warehouse-task-list__field">
        <label for="warehouseId">Warehouse Id</label>
        <InputText id="warehouseId" v-model="form.warehouseId" />
      </div>
      <div class="warehouse-task-list__field">
        <label for="productId">Product Id</label>
        <InputText id="productId" v-model="form.productId" />
      </div>
      <div class="warehouse-task-list__field">
        <label for="quantity">Quantity</label>
        <InputNumber id="quantity" v-model="form.quantity" />
      </div>
      <div class="warehouse-task-list__row">
        <div class="warehouse-task-list__field">
          <label for="sourceBinId">Source Bin Id (optional)</label>
          <InputText id="sourceBinId" v-model="form.sourceBinId" />
        </div>
        <div class="warehouse-task-list__field">
          <label for="destinationBinId">Destination Bin Id (optional)</label>
          <InputText id="destinationBinId" v-model="form.destinationBinId" />
        </div>
      </div>
      <div class="warehouse-task-list__row">
        <div class="warehouse-task-list__field">
          <label for="lotNumber">Lot (optional)</label>
          <InputText id="lotNumber" v-model="form.lotNumber" />
        </div>
        <div class="warehouse-task-list__field">
          <label for="batchNumber">Batch (optional)</label>
          <InputText id="batchNumber" v-model="form.batchNumber" />
        </div>
      </div>
      <div class="warehouse-task-list__field">
        <label for="priority">Priority</label>
        <Select id="priority" v-model="form.priority" :options="WAREHOUSE_TASK_PRIORITIES" />
      </div>
      <div class="warehouse-task-list__row">
        <div class="warehouse-task-list__field">
          <label for="sourceReferenceType">Source Document Type (optional)</label>
          <InputText id="sourceReferenceType" v-model="form.sourceReferenceType" placeholder="e.g. Purchase.GoodsReceipt" />
        </div>
        <div class="warehouse-task-list__field">
          <label for="sourceReferenceId">Source Document Id (optional)</label>
          <InputText id="sourceReferenceId" v-model="form.sourceReferenceId" />
        </div>
      </div>
      <div class="warehouse-task-list__field">
        <label for="remark">Remark</label>
        <InputText id="remark" v-model="form.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showCreateDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.warehouse-task-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.warehouse-task-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.warehouse-task-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.warehouse-task-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.warehouse-task-list__row {
  display: flex;
  gap: 0.75rem;
}
.warehouse-task-list__row .warehouse-task-list__field {
  flex: 1;
}
</style>
