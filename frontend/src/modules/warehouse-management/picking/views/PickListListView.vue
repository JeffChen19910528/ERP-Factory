<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { pickListsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { PICKING_STRATEGIES, type CreatePickListRequest, type PickingStrategy, type PickListDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const pickLists = ref<PickListDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreatePickListRequest>({
  shipmentId: '',
  strategy: 'Directed' as PickingStrategy,
  zoneCode: '',
  remark: ''
})

function resetForm() {
  form.shipmentId = ''
  form.strategy = 'Directed'
  form.zoneCode = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await pickListsApi.search()
    pickLists.value = result.items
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
    await pickListsApi.create({
      ...form,
      zoneCode: form.zoneCode || null,
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Pick List. The Shipment must exist, belong to this Company, and have Status = Picking.'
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
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="pick-list-list">
    <div class="pick-list-list__header">
      <h1>Pick Lists</h1>
      <Button
        v-if="auth.hasPermission('WarehouseManagement.Picking.Create')"
        label="New Pick List"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="pick-list-list__hint">
      A Pick List turns a Shipment already in Picking status into a directed or manual, confirmable
      picking process - one Pick List per Shipment, one Line per Shipment Line. Directed Picking suggests a
      Bin per Line and flags a mismatch as an Exception; Manual Picking accepts whatever Bin is confirmed.
    </p>

    <p v-if="errorMessage" class="pick-list-list__error">{{ errorMessage }}</p>

    <DataTable :value="pickLists" :loading="loading" dataKey="id" @row-click="(e) => router.push(`/warehouse-management/pick-lists/${e.data.id}`)">
      <Column field="shipmentId" header="Shipment" />
      <Column field="pickingStrategy" header="Strategy" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Lines">
        <template #body="{ data }">{{ data.lines?.length ?? 0 }}</template>
      </Column>
      <Column field="remark" header="Remark">
        <template #body="{ data }">{{ data.remark ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Pick List" modal :style="{ width: '34rem' }">
      <div class="pick-list-list__field">
        <label for="shipmentId">Shipment Id</label>
        <InputText id="shipmentId" v-model="form.shipmentId" />
      </div>
      <div class="pick-list-list__field">
        <label for="strategy">Picking Strategy</label>
        <Select id="strategy" v-model="form.strategy" :options="PICKING_STRATEGIES" />
      </div>
      <div class="pick-list-list__field">
        <label for="zoneCode">Zone Code (optional, Directed bin-suggestion hint)</label>
        <InputText id="zoneCode" v-model="form.zoneCode" />
      </div>
      <div class="pick-list-list__field">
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
.pick-list-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.pick-list-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.pick-list-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.pick-list-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.pick-list-list__row {
  display: flex;
  gap: 0.75rem;
}
.pick-list-list__row .pick-list-list__field {
  flex: 1;
}
</style>
