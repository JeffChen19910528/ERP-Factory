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
import { putAwayTasksApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { PUT_AWAY_STRATEGIES, type CreatePutAwayTaskRequest, type PutAwayStrategy, type PutAwayTaskDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const tasks = ref<PutAwayTaskDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreatePutAwayTaskRequest>({
  warehouseId: '',
  productId: '',
  quantity: 1,
  lotNumber: '',
  batchNumber: '',
  serialNumbers: '',
  strategy: 'NearestEmptyBin' as PutAwayStrategy,
  explicitBinId: '',
  zoneCode: '',
  priority: 'Medium',
  sourceReferenceType: '',
  sourceReferenceId: '',
  remark: ''
})

function resetForm() {
  form.warehouseId = ''
  form.productId = ''
  form.quantity = 1
  form.lotNumber = ''
  form.batchNumber = ''
  form.serialNumbers = ''
  form.strategy = 'NearestEmptyBin'
  form.explicitBinId = ''
  form.zoneCode = ''
  form.priority = 'Medium'
  form.sourceReferenceType = ''
  form.sourceReferenceId = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await putAwayTasksApi.search()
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
    await putAwayTasksApi.create({
      ...form,
      lotNumber: form.lotNumber || null,
      batchNumber: form.batchNumber || null,
      serialNumbers: form.serialNumbers || null,
      explicitBinId: form.explicitBinId || null,
      zoneCode: form.zoneCode || null,
      sourceReferenceType: form.sourceReferenceType || null,
      sourceReferenceId: form.sourceReferenceId || null,
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Put-away Task. The Warehouse/Product must exist and be Active; FixedBin/Manual strategies require an Explicit Bin Id in the same Warehouse.'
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
    case 'Confirmed':
      return 'info'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="put-away-list">
    <div class="put-away-list__header">
      <h1>Put-away Tasks</h1>
      <Button
        v-if="auth.hasPermission('WarehouseManagement.PutAway.Create')"
        label="New Put-away"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="put-away-list__hint">
      Put-away confirms and completes a Bin/Item destination for stock already received - each Put-away Task
      is a thin companion to its own Warehouse Task. A Directed put-away flags an Exception on any Bin/Item
      mismatch; Manual put-away tolerates a different Bin than suggested.
    </p>

    <p v-if="errorMessage" class="put-away-list__error">{{ errorMessage }}</p>

    <DataTable :value="tasks" :loading="loading" dataKey="id" @row-click="(e) => router.push(`/warehouse-management/put-away-tasks/${e.data.id}`)">
      <Column field="strategy" header="Strategy" />
      <Column field="suggestedBinId" header="Suggested Bin" />
      <Column header="Directed">
        <template #body="{ data }">{{ data.isDirected ? 'Yes' : 'No' }}</template>
      </Column>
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

    <Dialog v-model:visible="showCreateDialog" header="New Put-away Task" modal :style="{ width: '34rem' }">
      <div class="put-away-list__field">
        <label for="warehouseId">Warehouse Id</label>
        <InputText id="warehouseId" v-model="form.warehouseId" />
      </div>
      <div class="put-away-list__field">
        <label for="productId">Product Id</label>
        <InputText id="productId" v-model="form.productId" />
      </div>
      <div class="put-away-list__field">
        <label for="quantity">Quantity</label>
        <InputNumber id="quantity" v-model="form.quantity" />
      </div>
      <div class="put-away-list__row">
        <div class="put-away-list__field">
          <label for="lotNumber">Lot (optional)</label>
          <InputText id="lotNumber" v-model="form.lotNumber" />
        </div>
        <div class="put-away-list__field">
          <label for="batchNumber">Batch (optional)</label>
          <InputText id="batchNumber" v-model="form.batchNumber" />
        </div>
      </div>
      <div class="put-away-list__field">
        <label for="strategy">Strategy</label>
        <Select id="strategy" v-model="form.strategy" :options="PUT_AWAY_STRATEGIES" />
      </div>
      <div class="put-away-list__row">
        <div class="put-away-list__field">
          <label for="explicitBinId">Explicit Bin Id (required for FixedBin/Manual)</label>
          <InputText id="explicitBinId" v-model="form.explicitBinId" />
        </div>
        <div class="put-away-list__field">
          <label for="zoneCode">Zone Code (optional, for ZoneBased)</label>
          <InputText id="zoneCode" v-model="form.zoneCode" />
        </div>
      </div>
      <div class="put-away-list__row">
        <div class="put-away-list__field">
          <label for="sourceReferenceType">Source Document Type (optional)</label>
          <InputText id="sourceReferenceType" v-model="form.sourceReferenceType" placeholder="e.g. Purchase.GoodsReceipt" />
        </div>
        <div class="put-away-list__field">
          <label for="sourceReferenceId">Source Document Id (optional)</label>
          <InputText id="sourceReferenceId" v-model="form.sourceReferenceId" />
        </div>
      </div>
      <div class="put-away-list__field">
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
.put-away-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.put-away-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.put-away-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.put-away-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.put-away-list__row {
  display: flex;
  gap: 0.75rem;
}
.put-away-list__row .put-away-list__field {
  flex: 1;
}
</style>
