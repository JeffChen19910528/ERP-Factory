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
import { crossDockTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { CreateCrossDockTaskRequest, CrossDockTaskDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const tasks = ref<CrossDockTaskDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreateCrossDockTaskRequest>({
  warehouseId: '',
  productId: '',
  quantity: 1,
  sourceBinId: '',
  destinationBinId: '',
  lotNumber: '',
  batchNumber: '',
  serialNumbers: '',
  sourceReferenceType: '',
  sourceReferenceId: '',
  demandReferenceType: '',
  demandReferenceId: '',
  remark: ''
})

function resetForm() {
  form.warehouseId = ''
  form.productId = ''
  form.quantity = 1
  form.sourceBinId = ''
  form.destinationBinId = ''
  form.lotNumber = ''
  form.batchNumber = ''
  form.serialNumbers = ''
  form.sourceReferenceType = ''
  form.sourceReferenceId = ''
  form.demandReferenceType = ''
  form.demandReferenceId = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await crossDockTasksApi.search()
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
    await crossDockTasksApi.create({
      ...form,
      lotNumber: form.lotNumber || null,
      batchNumber: form.batchNumber || null,
      serialNumbers: form.serialNumbers || null,
      sourceReferenceType: form.sourceReferenceType || null,
      sourceReferenceId: form.sourceReferenceId || null,
      demandReferenceType: form.demandReferenceType || null,
      demandReferenceId: form.demandReferenceId || null,
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Cross Dock Task. The Source Bin must be an Active Receiving Bin and the Destination Bin must be an Active Staging or Shipping Bin, both in the same Warehouse.'
  } finally {
    saving.value = false
  }
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' | 'info' {
  switch (status) {
    case 'Completed':
      return 'success'
    case 'Exception':
      return 'danger'
    case 'Cancelled':
      return 'danger'
    case 'Confirmed':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="cross-dock-list">
    <div class="cross-dock-list__header">
      <h1>Cross Dock Tasks</h1>
      <Button
        v-if="auth.hasPermission('WarehouseManagement.CrossDock.Create')"
        label="New Cross Dock"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="cross-dock-list__hint">
      Cross Dock moves inbound stock directly from a Receiving Bin to a Staging/Shipping Bin, skipping
      Put-away and a later Picking trip. Each Cross Dock Task is a thin companion to its own Warehouse Task
      and requires all three of Source Bin, Item, and Destination Bin to be confirmed without a mismatch
      before it can be completed.
    </p>

    <p v-if="errorMessage" class="cross-dock-list__error">{{ errorMessage }}</p>

    <DataTable
      :value="tasks"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/warehouse-management/cross-dock-tasks/${e.data.id}`)"
    >
      <Column field="sourceBinId" header="Source Bin" />
      <Column field="destinationBinId" header="Destination Bin" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Item Confirmed">
        <template #body="{ data }">{{ data.isItemConfirmed ? 'Yes' : 'No' }}</template>
      </Column>
      <Column field="exceptionReason" header="Exception">
        <template #body="{ data }">{{ data.exceptionReason ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Cross Dock Task" modal :style="{ width: '34rem' }">
      <div class="cross-dock-list__field">
        <label for="warehouseId">Warehouse Id</label>
        <InputText id="warehouseId" v-model="form.warehouseId" />
      </div>
      <div class="cross-dock-list__field">
        <label for="productId">Product Id</label>
        <InputText id="productId" v-model="form.productId" />
      </div>
      <div class="cross-dock-list__field">
        <label for="quantity">Quantity</label>
        <InputNumber id="quantity" v-model="form.quantity" />
      </div>
      <div class="cross-dock-list__row">
        <div class="cross-dock-list__field">
          <label for="sourceBinId">Source Bin Id (Receiving)</label>
          <InputText id="sourceBinId" v-model="form.sourceBinId" />
        </div>
        <div class="cross-dock-list__field">
          <label for="destinationBinId">Destination Bin Id (Staging/Shipping)</label>
          <InputText id="destinationBinId" v-model="form.destinationBinId" />
        </div>
      </div>
      <div class="cross-dock-list__row">
        <div class="cross-dock-list__field">
          <label for="lotNumber">Lot (optional)</label>
          <InputText id="lotNumber" v-model="form.lotNumber" />
        </div>
        <div class="cross-dock-list__field">
          <label for="batchNumber">Batch (optional)</label>
          <InputText id="batchNumber" v-model="form.batchNumber" />
        </div>
      </div>
      <div class="cross-dock-list__field">
        <label for="serialNumbers">Serial(s) (optional)</label>
        <InputText id="serialNumbers" v-model="form.serialNumbers" />
      </div>
      <div class="cross-dock-list__row">
        <div class="cross-dock-list__field">
          <label for="sourceReferenceType">Source Document Type (optional)</label>
          <InputText id="sourceReferenceType" v-model="form.sourceReferenceType" placeholder="e.g. Purchase.GoodsReceipt" />
        </div>
        <div class="cross-dock-list__field">
          <label for="sourceReferenceId">Source Document Id (optional)</label>
          <InputText id="sourceReferenceId" v-model="form.sourceReferenceId" />
        </div>
      </div>
      <div class="cross-dock-list__row">
        <div class="cross-dock-list__field">
          <label for="demandReferenceType">Demand Document Type (optional)</label>
          <InputText id="demandReferenceType" v-model="form.demandReferenceType" placeholder="e.g. Sales.ShipmentLine" />
        </div>
        <div class="cross-dock-list__field">
          <label for="demandReferenceId">Demand Document Id (optional)</label>
          <InputText id="demandReferenceId" v-model="form.demandReferenceId" />
        </div>
      </div>
      <div class="cross-dock-list__field">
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
.cross-dock-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.cross-dock-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.cross-dock-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.cross-dock-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.cross-dock-list__row {
  display: flex;
  gap: 0.75rem;
}
.cross-dock-list__row .cross-dock-list__field {
  flex: 1;
}
</style>
