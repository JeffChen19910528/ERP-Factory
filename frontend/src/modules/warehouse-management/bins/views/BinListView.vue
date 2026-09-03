<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import { binsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { BIN_TYPES, type BinDto, type BinType, type CreateBinRequest } from '../types'

const auth = useAuthStore()
const bins = ref<BinDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showCreateDialog = ref(false)
const saving = ref(false)

const form = reactive<CreateBinRequest>({
  warehouseId: '',
  code: '',
  zoneCode: '',
  aisleCode: '',
  rackCode: '',
  shelfCode: '',
  binType: 'Storage' as BinType,
  capacityMaxQuantity: null,
  capacityUnitOfMeasure: '',
  remark: ''
})

function resetForm() {
  form.warehouseId = ''
  form.code = ''
  form.zoneCode = ''
  form.aisleCode = ''
  form.rackCode = ''
  form.shelfCode = ''
  form.binType = 'Storage'
  form.capacityMaxQuantity = null
  form.capacityUnitOfMeasure = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await binsApi.search()
    bins.value = result.items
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
    await binsApi.create({
      ...form,
      capacityUnitOfMeasure: form.capacityUnitOfMeasure || null,
      remark: form.remark || null
    })
    showCreateDialog.value = false
    await load()
  } catch (error) {
    errorMessage.value =
      'Failed to create Bin. The Warehouse must exist and be Active, and the Bin Code must be unique within that Warehouse.'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Bin may have changed since it was loaded.'
  }
}

const activate = (id: string) => withAction(() => binsApi.activate(id))
const block = (id: string) => withAction(() => binsApi.block(id))
const setUnderMaintenance = (id: string) => withAction(() => binsApi.setUnderMaintenance(id))
const markFull = (id: string) => withAction(() => binsApi.markFull(id))
const deactivate = (id: string) => withAction(() => binsApi.deactivate(id))

async function remove(id: string) {
  if (!confirm('Delete this Bin? Only Inactive Bins can be deleted.')) {
    return
  }
  await withAction(() => binsApi.remove(id))
}

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Blocked':
    case 'Full':
      return 'danger'
    case 'Maintenance':
      return 'warn'
    default:
      return 'secondary'
  }
}

onMounted(load)
</script>

<template>
  <div class="bin-list">
    <div class="bin-list__header">
      <h1>Bins</h1>
      <Button
        v-if="auth.hasPermission('WarehouseManagement.Bin.Create')"
        label="New Bin"
        icon="pi pi-plus"
        @click="openCreateDialog"
      />
    </div>

    <p class="bin-list__hint">
      A Bin is a physical storage location (Zone / Aisle / Rack / Shelf) inside a Warehouse. Bins do not
      hold inventory quantities themselves - the Inventory Stock Ledger remains the source of truth for
      what is actually on hand.
    </p>

    <p v-if="errorMessage" class="bin-list__error">{{ errorMessage }}</p>

    <DataTable :value="bins" :loading="loading" dataKey="id">
      <Column field="code" header="Code" />
      <Column header="Location">
        <template #body="{ data }">{{ data.zoneCode }} / {{ data.aisleCode }} / {{ data.rackCode }} / {{ data.shelfCode }}</template>
      </Column>
      <Column field="binType" header="Type" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Available">
        <template #body="{ data }">
          <Tag :value="data.isAvailable ? 'Yes' : 'No'" :severity="data.isAvailable ? 'success' : 'secondary'" />
        </template>
      </Column>
      <Column header="Capacity">
        <template #body="{ data }">
          {{ data.capacityMaxQuantity != null ? `${data.capacityMaxQuantity} ${data.capacityUnitOfMeasure ?? ''}` : 'Unlimited' }}
        </template>
      </Column>
      <Column header="Actions" v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') || auth.hasPermission('WarehouseManagement.Bin.Delete')">
        <template #body="{ data }">
          <div class="bin-list__actions">
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') && data.status !== 'Active'"
              label="Activate" size="small" text @click="activate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') && data.status !== 'Blocked'"
              label="Block" size="small" text severity="danger" @click="block(data.id)"
            />
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') && data.status !== 'Maintenance'"
              label="Maintenance" size="small" text severity="warn" @click="setUnderMaintenance(data.id)"
            />
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') && data.status !== 'Full'"
              label="Mark Full" size="small" text @click="markFull(data.id)"
            />
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.ChangeStatus') && data.status !== 'Inactive'"
              label="Deactivate" size="small" text severity="secondary" @click="deactivate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('WarehouseManagement.Bin.Delete') && data.status === 'Inactive'"
              icon="pi pi-trash" size="small" text severity="danger" @click="remove(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showCreateDialog" header="New Bin" modal :style="{ width: '32rem' }">
      <div class="bin-list__field">
        <label for="warehouseId">Warehouse Id</label>
        <InputText id="warehouseId" v-model="form.warehouseId" />
      </div>
      <div class="bin-list__field">
        <label for="code">Bin Code</label>
        <InputText id="code" v-model="form.code" placeholder="e.g. A-01-01-01" />
      </div>
      <div class="bin-list__row">
        <div class="bin-list__field">
          <label for="zoneCode">Zone</label>
          <InputText id="zoneCode" v-model="form.zoneCode" />
        </div>
        <div class="bin-list__field">
          <label for="aisleCode">Aisle</label>
          <InputText id="aisleCode" v-model="form.aisleCode" />
        </div>
        <div class="bin-list__field">
          <label for="rackCode">Rack</label>
          <InputText id="rackCode" v-model="form.rackCode" />
        </div>
        <div class="bin-list__field">
          <label for="shelfCode">Shelf</label>
          <InputText id="shelfCode" v-model="form.shelfCode" />
        </div>
      </div>
      <div class="bin-list__field">
        <label for="binType">Bin Type</label>
        <Select id="binType" v-model="form.binType" :options="BIN_TYPES" />
      </div>
      <div class="bin-list__row">
        <div class="bin-list__field">
          <label for="capacityMaxQuantity">Max Capacity (optional)</label>
          <InputNumber id="capacityMaxQuantity" v-model="form.capacityMaxQuantity" />
        </div>
        <div class="bin-list__field">
          <label for="capacityUnitOfMeasure">Unit</label>
          <InputText id="capacityUnitOfMeasure" v-model="form.capacityUnitOfMeasure" placeholder="e.g. EA, KG" />
        </div>
      </div>
      <div class="bin-list__field">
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
.bin-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.bin-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 44rem;
  margin-bottom: 1rem;
}
.bin-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.bin-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.bin-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.bin-list__row {
  display: flex;
  gap: 0.75rem;
}
.bin-list__row .bin-list__field {
  flex: 1;
}
</style>
